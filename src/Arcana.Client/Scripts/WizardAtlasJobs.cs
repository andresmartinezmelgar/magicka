using System.Diagnostics;
using Arcana.Core;
using Godot;

namespace Arcana.Client;

/// <summary>Una generación CPU a la vez; como máximo una subida de textura por fotograma.</summary>
internal static class WizardAtlasJobs
{
    internal sealed class Job(Func<WizardDirectionalAtlas.Input> capture,
        Action<ImageTexture, WizardSprites.AtlasSpec> commit)
    {
        internal readonly Func<WizardDirectionalAtlas.Input> Capture = capture;
        internal readonly Action<ImageTexture, WizardSprites.AtlasSpec> Commit = commit;
        internal readonly CancellationTokenSource Cancellation = new();
        internal Exception? Error { get; private set; }
        internal bool Finished { get; private set; }
        internal void Cancel() { if (!Finished) Cancellation.Cancel(); }
        internal void Complete(Exception? error = null)
        { Error = error; Finished = true; Cancellation.Dispose(); }
        internal void ThrowIfFailed()
        {
            if (Error != null) throw new InvalidDataException("No se pudieron preparar los sprites del mago.", Error);
        }
    }

    private static readonly Queue<Job> Waiting = [];
    private static Job? _active;
    private static Task<WizardDirectionalAtlas.Result>? _work;
    private static long _started;
    private static double _captureMilliseconds;
    internal static int Started { get; private set; }
    internal static int Uploaded { get; private set; }
    internal static int Enqueued { get; private set; }

    internal static Job Enqueue(Func<WizardDirectionalAtlas.Input> capture,
        Action<ImageTexture, WizardSprites.AtlasSpec> commit)
    {
        var job = new Job(capture, commit); Waiting.Enqueue(job); Enqueued++; return job;
    }

    // Solo Main llama a este método, en el hilo del motor. Nunca espera a Task.Result.
    internal static void Process()
    {
        if (_work != null)
        {
            if (!_work.IsCompleted) return;
            var job = _active!;
            try
            {
                var result = _work.GetAwaiter().GetResult(); // Ya ha terminado; no bloquea.
                if (!job.Cancellation.IsCancellationRequested)
                {
                    long uploadStarted = Stopwatch.GetTimestamp();
                    using var image = Image.CreateFromData(result.Spec.Width, result.Spec.Height, false,
                        Image.Format.Rgba8, result.Pixels);
                    image.FixAlphaEdges(); image.GenerateMipmaps();
                    var texture = ImageTexture.CreateFromImage(image);
                    try { job.Commit(texture, result.Spec); }
                    catch { texture.Dispose(); throw; }
                    Uploaded++;
                    Diagnostics.Info("sprites.generated", "Giros del mago preparados en segundo plano.",
                        new Dictionary<string, object?> { ["milliseconds"] = Stopwatch.GetElapsedTime(_started).TotalMilliseconds,
                            ["captureMilliseconds"] = _captureMilliseconds,
                            ["uploadMilliseconds"] = Stopwatch.GetElapsedTime(uploadStarted).TotalMilliseconds,
                            ["wizardType"] = result.Spec.Type });
                }
                job.Complete();
            }
            catch (OperationCanceledException) { job.Complete(); }
            catch (Exception error)
            {
                job.Complete(error);
                Diagnostics.Warn("sprites.generation_failed", "Se conserva el último sprite disponible.", error);
            }
            finally { _active = null; _work = null; }
            return;
        }
        while (Waiting.TryDequeue(out var next))
        {
            if (next.Cancellation.IsCancellationRequested) { next.Complete(); continue; }
            try
            {
                long captureStarted = Stopwatch.GetTimestamp();
                var input = next.Capture();
                _captureMilliseconds = Stopwatch.GetElapsedTime(captureStarted).TotalMilliseconds;
                var token = next.Cancellation.Token;
                _active = next; _started = Stopwatch.GetTimestamp(); Started++;
                _work = Task.Run(() => WizardDirectionalAtlas.Bake(input, token), token);
            }
            catch (Exception error) { _active = null; next.Complete(error); }
            return;
        }
    }

    internal static void Clear()
    {
        while (Waiting.TryDequeue(out var job)) { job.Cancel(); job.Complete(); }
        // No se espera al trabajador al cerrar ni se le permite publicar en otra escena.
        // Process recogerá su resultado cancelado si se vuelve a usar el coordinador.
        _active?.Cancel();
    }
}
