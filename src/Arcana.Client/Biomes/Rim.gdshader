shader_type spatial;
render_mode unshaded, cull_disabled;
uniform int biome;
uniform vec4 base : source_color;
uniform vec4 trim : source_color;
uniform vec4 accent : source_color;
varying vec3 world;

void vertex() {
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	vec2 p = world.xz;
	float h = world.y;
	bool wood = (biome == 0 || biome == 8);
	float span = wood ? 3.0 : 1.5;
	vec2 joint = abs(fract((p + 0.5 * span) / span) - 0.5) * span;
	float brick = step(0.82, h);
	float course = (wood ? 0.5 : 1.0) * (1.0 - smoothstep(0.012,0.042,abs(h-0.42)));
	vec3 col = mix(base.rgb, trim.rgb, wood ? smoothstep(0.15,0.91,h)*0.84 : brick);
	vec2 seam = abs(fract((p + 0.37 + course*0.12) / span) - 0.5) * span;
	float bevel = 1.0 - smoothstep(0.012,0.062,min(seam.x,seam.y));
	float inlay = 1.0-smoothstep(0.025,0.063,min(joint.x,joint.y));
	col *= 0.70 + 0.29 * h + 0.09 * sin(dot(floor(p*9.0), vec2(19.2,31.0)));
	col *= 1.0 - 0.44 * bevel - 0.44 * course;
	col = mix(col, accent.rgb, brick * inlay * (wood ? 0.16 : 0.45));
	ALBEDO = col;
}
