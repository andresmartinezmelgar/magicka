shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
uniform int biome;
uniform vec4 tint : source_color;
varying float strength;
varying float warm;

void vertex() {
	vec4 seed = INSTANCE_CUSTOM;
	float phase = seed.z*6.283185;
	bool snow = biome == 5;
	bool embers = biome == 6;
	bool leaves = biome == 0;
	float t = TIME*(0.62+seed.w*0.74);
	vec2 wind = vec2(0.19,-0.22);
	if (snow || leaves) {
		wind = snow ? vec2(0.51,1.56) : vec2(0.72,0.44);
	} else if (embers) {
		wind = vec2(0.18,-1.23);
	} else if (biome == 4) {
		wind = vec2(1.34,0.1);
	}
	vec2 focus = INV_VIEW_MATRIX[3].xz - vec2(0.0,21.0);
	vec2 span = vec2(76.0,52.0);
	vec2 p = (seed.xy-0.5)*span + t*wind;
	p += vec2(sin(t+phase),cos(t*0.7+phase))*0.39;
	p = mod(p-focus+0.5*span,span)-0.5*span;
	float fade = 1.0-smoothstep(0.43,0.5,max(abs(p.x)/span.x,abs(p.y)/span.y));
	float turn = t*1.3 + phase;
	vec2 unit = vec2(cos(turn),sin(turn));
	vec2 local = mat2(unit,vec2(-unit.y,unit.x))*VERTEX.xz;
	float size = mix(0.19,0.46,seed.w)*(leaves ? 1.42 : 1.0);
	VERTEX = vec3(focus.x+p.x,0.11+seed.z*0.73,focus.y+p.y);
	VERTEX.xz += local*size;
	strength = fade*(0.35+0.35*sin(t*1.9+phase));
	warm = seed.w;
}

void fragment() {
	vec2 q = UV*2.0-1.0;
	float glow = max(0.0,1.0-dot(q,q));
	float shape = glow*glow;
	if (biome == 0) {
		shape = 1.0-smoothstep(0.7,1.0,abs(q.x)+abs(q.y)*2.1);
	} else if (biome == 3 || biome == 5 || biome == 7) {
		shape = max(shape,glow*(1.0-smoothstep(0.04,0.15,min(abs(q.x),abs(q.y)))));
	}
	ALBEDO = mix(tint.rgb,vec3(1.0,0.95,0.79),warm*0.46);
	ALPHA = strength*shape;
}
