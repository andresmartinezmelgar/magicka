using Arcana.Core;
using Godot;

namespace Arcana.Client;

public partial class WizardVisual : Node3D
{
    private Node3D _body = null!;
    private Sprite3D _sprite = null!;
    private WizardSprites.Atlas _atlas = null!;
    private readonly WizardOutfitTexture _outfitTexture = new();
    private Texture2D _spriteTexture = null!;
    private ShaderMaterial _spriteMaterial = null!;
    private MeshInstance3D _shadow = null!;
    private WizardType _wizardType;
    private bool _local, _compactEnemy;
    private int _team, _facingDirection;
    private readonly WizardFacing _facing = new();
    private float _castPose, _hitFlash, _previousHealth, _renderedFlash = -1;
    private readonly WizardMotion _motion = new();
    private bool _wasAlive;
    private int _deaths;
    internal Sprite3D Sprite => _sprite;
    internal Vector3? CastingOrigin
    {
        get
        {
            if (_renderedFrame < 0 || _renderedFrame % WizardSprites.Poses != 3 || !_body.Visible ||
                _outfitTexture.Spec.CastOrigins is not { } origins) return null;
            var point = origins[_renderedFrame / WizardSprites.Poses];
            var feet = _outfitTexture.Spec.Frames[_renderedFrame];
            float pixels = _outfitTexture.Spec.PixelSize;
            return _sprite.ToGlobal(new((point.AnchorX - feet.AnchorX) * pixels,
                (feet.AnchorY - point.AnchorY) * pixels, .01f));
        }
    }
    private MeshInstance3D _shield = null!, _halo = null!, _ghost = null!;
    private Label3D _name = null!;
    private Node3D _healthRoot = null!;
    private MeshInstance3D _healthFill = null!;
    private MeshInstance3D _shieldFill = null!, _shieldTrack = null!;
    private Label3D _shieldAmount = null!;
    private MeshInstance3D _affinityRing = null!;
    private MeshInstance3D _arcaneMark = null!;
    private MeshInstance3D _lightningStun = null!;
    internal bool NameVisible => _name.Visible;
    internal bool ArcaneMarkVisible => _arcaneMark.Visible;
    internal bool LightningStunVisible => _lightningStun.Visible;
    private Color _color;
    private Color? _enemyTint;
    internal Color? EnemyTintForVerification => _enemyTint;
    internal void SetEnemyTint(Color? color)
    {
        if (_enemyTint == color) return;
        _enemyTint = color;
        _spriteMaterial.SetShaderParameter("special_tint", color ?? Colors.White);
        _spriteMaterial.SetShaderParameter("special_strength", color.HasValue ? 1f : 0f);
    }
    private Node3D _elementsRoot = null!;
    private readonly List<MeshInstance3D> _elementFills = [];
    private readonly List<Label3D> _elementKeys = [];
    private Element[] _lastCastElements = [];
    private readonly Element?[] _slotElements = new Element?[3];
    private readonly List<StandardMaterial3D> _elementMaterials = [];
    private ShaderMaterial _shieldMaterial = null!;
    private Basis _billboardBasis;
    private int _renderedFrame = -1;
    private Vector2 _renderedOffset;
    private float _healthFraction = -1, _shieldFraction = -1;
    private (string? Name, WizardType Type, int Status, int Respawn) _nameState;
    private (double Amount, float Maximum) _shieldReading = (-1, -1);
    private Color? _shieldColor;
    internal Element[] DisplayedElements { get; private set; } = [];
    internal int ElementSlotCount => _elementFills.Count;
    internal bool ElementSlotsVisible => _elementsRoot.Visible;
    public override void _ExitTree()
    {
        if (_sprite != null)
        {
            _sprite.Texture = null;
            _sprite.MaterialOverride = null;
        }
        _spriteMaterial?.Dispose();
        _outfitTexture.Dispose();
        _equipmentAuraMaterial?.Dispose(); _equipmentAuraMaterial = null;
        _mythicEyeMaterial?.Dispose(); _mythicEyeMaterial = null;
    }

    public void Build(WizardSnapshot p, bool local, bool compactEnemy = false)
    {
        _compactEnemy = compactEnemy;
        _arcaneMark = AreaVisuals.Piece(this, AreaVisuals.Pattern.ArcaneAura);
        _arcaneMark.Name = "ArcaneMark"; _arcaneMark.Position = new(0, .08f, 0); _arcaneMark.Scale = new(.8f, 1, .8f); _arcaneMark.Visible = p.ArcaneMarked;
        _lightningStun = AreaVisuals.Piece(this, AreaVisuals.Pattern.LightningAura);
        _lightningStun.Name = "LightningStun"; _lightningStun.Position = new(0, 2.7f, 0);
        _lightningStun.Scale = new(.35f, 1, .35f); _lightningStun.Visible = p.Stunned;
        _color = p.Team == 0 ? Ui.Blue : Ui.Red;
        _team = p.Team; _wizardType = p.WizardType; _local = local;
        _facing.Reset(p.Facing);
        _previousHealth = p.Health;
        _wasAlive = p.Alive;
        Position = ArenaRenderer.World(p.Position);
        _body = new Node3D(); AddChild(_body);
        _atlas = WizardSprites.Load(p.WizardType);
        _spriteTexture = _outfitTexture.Get(_atlas, WizardLook.From(p.WizardType, p.Equipment));
        _spriteMaterial = WizardSprites.Material(_spriteTexture, p.Team);
        var spec = _outfitTexture.Spec;
        _sprite = new Sprite3D { Name = "WizardSprite", Texture = _spriteTexture, Hframes = WizardSprites.FrameColumns(spec),
            Vframes = WizardSprites.FrameRows(spec), PixelSize = spec.PixelSize, Offset = WizardSprites.Offset(spec, 0),
            MaterialOverride = _spriteMaterial, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        _body.AddChild(_sprite);
        _renderedOffset = WizardSprites.Offset(spec, 0);
        _shadow = Mesh(this, new CylinderMesh { TopRadius = 0.48f, BottomRadius = 0.48f, Height = 0.01f, RadialSegments = 24 }, new(0, 0.015f, 0),
            new StandardMaterial3D { AlbedoColor = new Color(0, 0, 0, 0.28f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded });
        _shadow.Scale = new(1.25f, 1, 0.8f); _shadow.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        Color affinityColor = Ui.WizardColor(p.WizardType);
        _halo = Mesh(this, new TorusMesh { InnerRadius = local ? 0.63f : 0.56f, OuterRadius = local ? 0.72f : 0.6f, Rings = 32, RingSegments = 8 }, new(0, 0.05f, 0),
            new StandardMaterial3D { AlbedoColor = _color, EmissionEnabled = true, Emission = _color, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded });
        _affinityRing = Mesh(this, new TorusMesh { InnerRadius = 0.82f, OuterRadius = 0.86f, Rings = 24, RingSegments = 6 }, new(0, 0.055f, 0),
            new StandardMaterial3D { AlbedoColor = affinityColor, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded });
        // El material animado conserva el tamaño y la geometría de colisión previos.
        var shieldMat = ShieldArt.Bubble();
        _shieldMaterial = shieldMat;
        _shield = Mesh(this, new SphereMesh { Radius = 1.05f, Height = 3.1f }, new(0, 1.45f, 0), shieldMat);
        _shield.Name = "ProtectionBubble";
        BuildProtectionBands();
        _ghost = Mesh(this, new SphereMesh { Radius = 0.4f, Height = 1.5f }, new(0, 0.7f, 0),
            new StandardMaterial3D { AlbedoColor = new Color(_color.R, _color.G, _color.B, 0.14f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha });
        _name = new Label3D { Text = p.Name, Visible = !compactEnemy, FontSize = 34, PixelSize = 0.013f,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = local ? Ui.Text : _color, OutlineModulate = new("060a12"), OutlineSize = 10, NoDepthTest = true };
        AddChild(_name);
        _healthRoot = new Node3D(); AddChild(_healthRoot);
        Mesh(_healthRoot, new BoxMesh { Size = new(1.42f, 0.13f, 0.025f) }, Vector3.Zero, new StandardMaterial3D { AlbedoColor = new("121c28"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded });
        _healthFill = Mesh(_healthRoot, new BoxMesh { Size = new(1.34f, 0.09f, 0.04f) }, new(0, 0, 0.03f),
            new StandardMaterial3D { AlbedoColor = local ? Ui.Health : _color, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded });
        _shieldTrack = Mesh(_healthRoot, new BoxMesh { Size = new(1.42f, compactEnemy ? 0.12f : 0.14f, 0.025f) }, new(0, compactEnemy ? 0.16f : 0.19f, 0),
            new StandardMaterial3D { AlbedoColor = new(compactEnemy ? "132a3b" : "332b0b"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded });
        _shieldTrack.Name = "ShieldTrack";
        _shieldFill = Mesh(_healthRoot, new BoxMesh { Size = new(1.34f, compactEnemy ? 0.08f : 0.10f, 0.04f) }, new(0, compactEnemy ? 0.16f : 0.19f, 0.03f),
            new StandardMaterial3D { AlbedoColor = compactEnemy ? Ui.EnemyShield : Ui.Shield, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded });
        _shieldFill.Name = "ShieldFill";
        _shieldAmount = new Label3D { Name = "ShieldAmount", Position = new(0, 0.48f, 0.06f), FontSize = 30, PixelSize = 0.012f,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = Ui.Shield,
            OutlineModulate = new("060a12"), OutlineSize = 8, NoDepthTest = true };
        _healthRoot.AddChild(_shieldAmount);
        _elementsRoot = new Node3D { Name = "PreparedElements" }; AddChild(_elementsRoot);
        for (int i = 0; i < 3; i++)
        {
            float x = (i - 1) * 0.4f;
            Mesh(_elementsRoot, new BoxMesh { Size = new(0.36f, 0.36f, 0.03f) }, new(x, 0, 0),
                new StandardMaterial3D { AlbedoColor = new("8b9bb0"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, NoDepthTest = true });
            var fill = Mesh(_elementsRoot, new BoxMesh { Size = new(0.29f, 0.29f, 0.04f) }, new(x, 0, 0.035f),
                new StandardMaterial3D { AlbedoColor = new("111c2b"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, NoDepthTest = true });
            _elementFills.Add(fill);
            _elementMaterials.Add((StandardMaterial3D)fill.MaterialOverride);
            var key = new Label3D { Position = new(x, 0, 0.075f), FontSize = 25, PixelSize = 0.008f,
                Modulate = new("09111e"), OutlineSize = 0, NoDepthTest = true };
            _elementsRoot.AddChild(key); _elementKeys.Add(key);
        }
    }
    private static MeshInstance3D Mesh(Node3D parent, Godot.Mesh mesh, Vector3 position, Material material)
    {
        var node = new MeshInstance3D { Mesh = mesh, Position = position, MaterialOverride = material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; parent.AddChild(node); return node;
    }
    internal void ResetForReuse(WizardSnapshot p, double sampleTime = 0, double interpolationDelay = 0)
    {
        _motion.Advance(p.Position, sampleTime, 0, interpolationDelay, true);
        _wasAlive = p.Alive; _deaths = p.Deaths; _previousHealth = p.Health;
        _hitFlash = _castPose = 0; _lastCastElements = [];
        _facing.Reset(p.Facing);
    }

    public void Update(WizardSnapshot p, float dt, float time, Camera3D camera, double sampleTime, double interpolationDelay,
        EquipmentOutfit? outfitPreview = null)
    {
        bool lifeChanged = p.Alive != _wasAlive || p.Deaths != _deaths;
        _motion.Advance(p.Position, sampleTime, dt, interpolationDelay,
            lifeChanged || p.Frozen > 0 || p.Stunned);
        if (lifeChanged) _facing.Reset(p.Facing);
        _lightningStun.Visible = p.Alive && p.Stunned;
        if (_lightningStun.Visible) _lightningStun.Rotation = new(0, time * 8, 0);
        _wasAlive = p.Alive; _deaths = p.Deaths;
        Position = ArenaRenderer.World(_motion.Position);
        bool appearanceChanged = _wizardType != p.WizardType || _team != p.Team;
        if (appearanceChanged)
        {
            _wizardType = p.WizardType; _team = p.Team; _enemyTint = null;
            _spriteMaterial.SetShaderParameter("team_color", _team == 0 ? Ui.Blue : Ui.Red);
            _spriteMaterial.SetShaderParameter("special_strength", 0f);
            _color = _team == 0 ? Ui.Blue : Ui.Red;
            var halo = (StandardMaterial3D)_halo.MaterialOverride; halo.AlbedoColor = halo.Emission = _color;
            ((StandardMaterial3D)_affinityRing.MaterialOverride).AlbedoColor = Ui.WizardColor(_wizardType);
            ((StandardMaterial3D)_healthFill.MaterialOverride).AlbedoColor = _local ? Ui.Health : _color;
            ((StandardMaterial3D)_ghost.MaterialOverride).AlbedoColor = new(_color.R, _color.G, _color.B, 0.14f);
            _name.Modulate = _local ? Ui.Text : _color;
        }
        _atlas = WizardSprites.Load(_wizardType);
        var texture = _outfitTexture.Get(_atlas, outfitPreview is { } preview
            ? WizardLook.Preview(preview, p.WizardType) : WizardLook.From(p.WizardType, p.Equipment));
        if (!ReferenceEquals(_spriteTexture, texture))
        {
            _sprite.Frame = 0;
            _sprite.Hframes = WizardSprites.FrameColumns(_outfitTexture.Spec);
            _sprite.Vframes = WizardSprites.FrameRows(_outfitTexture.Spec);
            _sprite.PixelSize = _outfitTexture.Spec.PixelSize;
            _sprite.Texture = _spriteTexture = texture;
            WizardSprites.SetTexture(_spriteMaterial, texture);
            _renderedFrame = -1;
        }
        bool moving = p.Alive && p.Frozen <= 0 && !p.Stunned && _motion.Walking;
        _castPose = Math.Max(0, _castPose - dt);
        bool casting = !p.Stunned && (p.Casting || _castPose > 0);
        // El apuntado de combate no determina hacia dónde camina el sprite.
        var facing = !casting && _motion.FacingDirection != V2.Zero ? _motion.FacingDirection : p.Facing;
        _facingDirection = _facing.Advance(facing, dt, casting, !p.Alive || p.Frozen > 0 || p.Stunned);
        int pose = !p.Alive || p.Frozen > 0 || p.Stunned ? 0 : casting ? 3 : moving ? (int)(_motion.WalkCycle * 2) : 0;
        int frame = _outfitTexture.Frame(_facingDirection, pose);
        if (_renderedFrame != frame) { _sprite.Frame = frame; _renderedFrame = frame; }
        Vector2 offset = WizardSprites.Offset(_outfitTexture.Spec, frame);
        if (_renderedOffset != offset) { _sprite.Offset = offset; _renderedOffset = offset; }
        var basis = camera.GlobalBasis;
        if (_billboardBasis != basis || appearanceChanged)
        {
            _billboardBasis = basis;
            _body.Basis = _healthRoot.Basis = _elementsRoot.Basis = basis;
            _healthRoot.Position = basis.Y * 2.25f;
            _name.Position = basis.Y * (p.WizardType == WizardType.Balanced ? 3.22f : 3.54f);
            _elementsRoot.Position = basis.Y * (p.WizardType == WizardType.Balanced ? 3.65f : 4.02f);
        }
        _body.Position = basis.Y * (moving ? Math.Abs(Mathf.Sin(_motion.WalkCycle * Mathf.Tau)) * 0.025f : 0) + new Vector3(0, 0.03f, 0);
        _body.Visible = p.Alive; _ghost.Visible = !p.Alive; _halo.Visible = _shadow.Visible = p.Alive;
        UpdateMythicEyes(p, frame);
        UpdateEquipmentAura(p);
        _arcaneMark.Visible = p.Alive && p.ArcaneMarked;
        _hitFlash = Math.Max(0, _hitFlash - dt);
        if (p.Alive && p.Health < _previousHealth - 0.5f) _hitFlash = 0.12f;
        _previousHealth = p.Health;
        float flash = _hitFlash / 0.12f * 0.5f;
        if (Math.Abs(flash - _renderedFlash) > 0.001f)
        { _spriteMaterial.SetShaderParameter("hit_flash", flash); _renderedFlash = flash; }
        _elementsRoot.Visible = p.Alive;
        var elements = p.DisplayElements.Length > 0 ? p.DisplayElements : _castPose > 0 ? _lastCastElements : [];
        DisplayedElements = p.Alive ? elements : [];
        for (int i = 0; i < 3; i++)
        {
            Element? value = p.Alive && i < elements.Length ? elements[i] : null;
            if (_slotElements[i] == value) continue;
            _slotElements[i] = value;
            _elementMaterials[i].AlbedoColor = value is Element selected ? Ui.ElementColor(selected) : new("111c2b");
            _elementKeys[i].Text = value is Element key ? Ui.ElementKey(key) : "";
        }
        _affinityRing.Visible = p.Alive && p.WizardType != WizardType.Balanced;
        _affinityRing.Scale = Vector3.One * (1 + Mathf.Sin(time * 2 + p.Id) * 0.04f);
        bool spawnProtected = p.Alive && p.InvulnerableSeconds > 0;
        bool protectedBody = p.Alive && (p.Shield > 0 || p.Frozen > 0 || spawnProtected);
        _shield.Visible = protectedBody && (!_compactEnemy || p.Frozen > 0 || spawnProtected) && (!p.Ward.Contains(Element.Earth) || p.Frozen > 0 || spawnProtected);
        if (protectedBody && (!_compactEnemy || _shield.Visible))
        {
            var c = p.Frozen > 0 ? Ui.ElementColor(Element.Cold) : p.Ward.Length > 0 ? Ui.SpellColor(p.Ward) : Ui.Shield;
            c.A = p.Frozen > 0 ? (_enemyTint.HasValue ? 0.18f : 0.42f) : 0.12f + 0.10f * Math.Clamp(p.Shield / Ui.ShieldMaximum(p), 0, 1);
            if (p.Shield > 0 && p.Frozen <= 0) c.A += (p.ShieldCharges - 1) * 0.035f * Math.Clamp(p.Shield / Ui.ShieldMaximum(p), 0, 1);
            if (spawnProtected) c = new Color(new Color("fff2a3"), 0.20f + 0.035f * Mathf.Sin(time * 12));
            if (_shieldColor != c) _shieldColor = c;
            ShieldArt.UpdateBubble(_shieldMaterial, p.Ward, c,
                p.Shield > 0 ? Math.Clamp(p.Shield / Ui.ShieldMaximum(p), 0, 1) : 1,
                p.ShieldCharges, p.Frozen > 0, spawnProtected);
            _shield.Scale = Vector3.One * (1 + Mathf.Sin(time * 3) * 0.03f);
        }
        UpdateProtectionBands(p, time);
        int status = !p.Alive ? 5 : spawnProtected ? 4 : p.Stunned ? 6 : p.Frozen > 0 ? 3 : p.Burning > 0 ? 2 : p.WaterSlowed ? 7 : p.Wet > 0 ? 1 : 0;
        var nameState = (p.Name, p.WizardType, status, !p.Alive ? Mathf.CeilToInt(p.Respawn) : 0);
        _name.Visible = !_compactEnemy;
        if (!_compactEnemy && _nameState != nameState)
        {
            _nameState = nameState;
            _name.Text = p.Name + (!p.Alive ? $"  {nameState.Item4}s" : spawnProtected ? "  INMUNE" : p.Stunned ? "  ATURDIDO" : p.Frozen > 0 ? "  CONGELADO" : p.Burning > 0 ? "  FUEGO" : p.WaterSlowed ? "  RALENTIZADO" : p.Wet > 0 ? "  MOJADO" : "")
                + (p.WizardType != WizardType.Balanced ? "\n" + WizardTypes.Name(p.WizardType) : "");
        }
        _healthRoot.Visible = p.Alive;
        float hp = Math.Clamp(p.Health / p.MaxHealth, 0, 1);
        _healthFill.Visible = p.Health > 0;
        if (_healthFraction != hp)
        { _healthFill.Scale = new(hp, 1, 1); _healthFill.Position = new(-(1 - hp) * 0.67f, 0, 0.03f); _healthFraction = hp; }
        bool shielded = p.Alive && p.Shield > 0;
        _shieldTrack.Visible = _shieldFill.Visible = shielded;
        _shieldAmount.Visible = shielded && !_compactEnemy;
        if (shielded)
        {
            float maximum = _compactEnemy && p.ShieldMax <= 0 ? p.Shield : Ui.ShieldMaximum(p);
            float fraction = Math.Clamp(p.Shield / maximum, 0, 1);
            if (_shieldFraction != fraction)
            { _shieldFill.Scale = new(fraction, 1, 1); _shieldFill.Position = new(-(1 - fraction) * 0.67f, _compactEnemy ? 0.16f : 0.19f, 0.03f); _shieldFraction = fraction; }
            var reading = (Math.Ceiling(p.Shield), Ui.ShieldMaximum(p));
            if (!_compactEnemy && _shieldReading != reading)
            { _shieldAmount.Text = $"{reading.Item1:0}/{reading.Item2:0}"; _shieldReading = reading; }
        }
    }
    public void PlayCastPose(Element[]? elements = null)
    { _castPose = 0.28f; _lastCastElements = elements?.Take(3).ToArray() ?? []; }
}
