shader_type spatial;
render_mode cull_disabled, ambient_light_disabled, specular_disabled;

// Tanto las caras del suelo como el plano exterior leen coordenadas del mundo.
// Las derivadas de la máscara continúan a través de pasillos y juntas de sector.
uniform int biome;
uniform sampler2D shape : filter_linear_mipmap, repeat_disable;
uniform sampler2D field : filter_linear_mipmap, repeat_enable;
uniform vec4 shade : source_color;
uniform vec4 earth : source_color;
uniform vec4 light_tint : source_color;
uniform vec4 accent : source_color;
uniform vec4 outside : source_color;
varying vec3 world;

void vertex() {
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

vec2 dice(vec2 p) {
	vec3 v = fract(vec3(p.xyx) * vec3(0.1031, 0.1030, 0.0973));
	v += dot(v, v.yzx + 33.33);
	return fract((v.xx + v.yz) * v.zy);
}

float paint(float x, float width) {
	return 1.0 - smoothstep(width * 0.5, width, abs(x));
}

float band(float x, float width) {
	return paint(fract(x + 0.5) - 0.5, width);
}

// Losa biselada con juntas erosionadas. Los huecos se abren en las esquinas.
vec3 masonry(vec2 uv, vec3 base, float chip) {
	uv.x += mod(floor(uv.y), 2.0) * 0.5;
	vec2 id = floor(uv);
	vec2 r = dice(id);
	vec2 q = fract(uv);
	vec2 v = abs(q - 0.5);
	float d = min(0.5 - max(v.x,v.y), (0.95 - v.x - v.y)*0.7);
	d += (chip - 0.5) * 0.056;
	float face = smoothstep(0.002,0.038,d);
	float bevel = (1.0 - smoothstep(0.03,0.08,d)) * face;
	float top = min(q.x,q.y) < min(1.0-q.x,1.0-q.y) ? 1.0 : -0.85;
	base *= 0.9 + r.x * 0.21 + (q.y - q.x)*0.04;
	base = mix(base * 0.54, base, face) + top * bevel * light_tint.rgb * 0.16;
	float cut = q.x + (q.y-0.65)*0.41 + 0.28 * chip;
	return base * (1.0 - 0.21 * paint(cut - r.y, 0.027) * step(0.89,r.y));
}

// Las dos distancias más cortas definen fracturas sin un patrón de cuadrícula.
vec3 facets(vec2 p) {
	vec2 cell = floor(p);
	vec2 f = p - cell;
	vec2 near = vec2(5.0);
	vec2 closest = vec2(0.0);
	for (int j=-1; j<=1; j++) {
		for (int i=-1; i<=1; i++) {
			vec2 off = vec2(float(i),float(j));
			vec2 v = off + 0.13 + dice(cell + off)*0.74 - f;
			float d = dot(v,v);
			if (d < near.x) {
				near.y = near.x;
				near.x = d;
				closest = v;
			} else {
				near.y = min(near.y,d);
			}
		}
	}
	return vec3(near.y-near.x, closest);
}

// Teselas, guijarros y matas. Se dispersan en superficie, sin añadir nodos.
vec3 scatter(vec2 p, vec3 c, float amount, bool grass) {
	vec2 id = floor(p);
	vec2 r = dice(id + vec2(29.0,7.0));
	vec2 q = (fract(p) - 0.19 - r*0.62) * vec2(1.0,1.2);
	q *= 0.8 + r.y*0.7;
	q.x += q.y * (0.7 - 1.4*r.x);
	float seed = dice(id).x;
	float mark = 0.0;
	if (grass) {
		float stem = min(abs(q.x + q.y*0.16), abs(abs(q.x)-0.02 + q.y*0.62));
		mark = paint(stem,0.048) * smoothstep(-0.2,-0.05,q.y) * (1.0 - smoothstep(0.0,0.052,q.y));
		mark += paint(q.x + 0.06,0.058)*paint(q.y + 0.12,0.058)*step(0.83,r.y);
	} else {
		mark = paint(abs(q.x) + 1.4*abs(q.y), 0.115);
		mark += paint(length(q-vec2(0.13,0.07)),0.045);
	}
	vec3 pigment = (r.y > 0.90 && seed > 0.28) ? accent.rgb : (r.x > 0.48 ? light_tint.rgb : shade.rgb*0.89);
	return mix(c, pigment, mark * smoothstep(seed,seed+0.18,amount) * 0.55);
}

// Pavimento celeste del santuario. Los arcos y estrellas son incrustaciones
// de la piedra, sin brillos intermitentes como los indicadores de combate.
vec3 observatory(vec2 p, vec3 base, float wear) {
	float r = length(p);
	float a = atan(p.y, p.x + 0.00001);
	float spoke = abs(fract(a*1.909859+0.5)-0.5);
	float disk = 1.0 - smoothstep(7.85,8.0,r);
	float arc = band(r/3.9,0.021);
	float ring = max(paint(r-7.45,0.065),paint(r-5.62,0.052));
	float ticks = band(a*15.278875,0.122)*paint(r-7.64,0.17);
	float star = max(paint(r-5.3+spoke*5.2,0.11),paint(r-2.7-spoke*4.8,0.09));
	vec2 jewel = vec2(spoke*3.1,r-6.49);
	float moon = paint(length(jewel),0.50)*(1.0-paint(length(jewel-vec2(0.17,0.18)),0.42));
	base = mix(base, shade.rgb, 0.36*disk);
	base = mix(base,light_tint.rgb,0.38*max(arc,star));
	base = mix(base,accent.rgb,clamp((ring+ticks+moon+star*0.4)*(0.55+0.24*wear),0.0,0.82));
	return base;
}

void fragment() {
	vec2 p = world.xz;
	vec2 mask_uv = 0.5 + p / vec2(textureSize(shape,0));
	vec2 blur = textureLod(shape,mask_uv,2.1).rg;
	vec2 detail = textureLod(shape,mask_uv,0.72).rg;
	float soft = blur.r;
	float near = detail.r;
	float broad = textureLod(shape,mask_uv,3.55).r;
	float border = clamp((1.0-soft)*1.5+(1.0-broad)*0.65,0.0,1.0);
	float n = texture(field,p/103.0).r;
	float patch = texture(field,p/31.0).r;
	float chip = texture(field,p/8.2).r;
	float dust = dice(floor(p*9.0)).y;
	float drift = 0.5 + (n*0.60+patch*0.28+chip*0.12 - 0.5) * 0.64;
	vec3 c = mix(shade.rgb,earth.rgb,smoothstep(0.03,0.60,drift));
	c = mix(c,light_tint.rgb,smoothstep(0.49,0.94,drift)*0.82);
	if (world.y < -0.1) {
		c = outside.rgb*(0.6+drift*0.65);
		if (biome==4 || biome==8 || biome==5) {
			// Agua detrás de la orilla o bajo las placas de hielo.
			vec2 current = vec2(0.005,-0.003)*TIME;
			float ripple = texture(field, p*vec2(0.025,0.080)+current).r;
			float crest = paint(ripple+0.19*patch-0.64,0.055);
			vec3 tint = biome==4 ? accent.rgb : light_tint.rgb;
			c = mix(c,tint,(0.32*soft+0.12*crest+0.10*ripple)*smoothstep(0.06,0.7,drift));
		} else if (biome==6) {
			float pulse = texture(field,p/34.0+TIME*0.005).r;
			c = mix(c,accent.rgb,smoothstep(0.28,0.74,pulse*0.56+patch*0.44));
			c += vec3(0.15,0.08,0.0)*paint(pulse-0.49,0.055);
		} else if (biome==3 || biome==7 || biome==9) {
			c += light_tint.rgb*0.16*pow(patch,2.0);
			c += accent.rgb*0.28*step(0.994,dust)*smoothstep(0.4,0.8,n);
		} else {
			c = mix(c,shade.rgb,smoothstep(0.45,0.79,patch)*0.65);
		}
		float ao = clamp(detail.g*2.7 + blur.g*1.35,0.0,0.78);
		c *= 1.0-0.32*near;
		c = mix(c,earth.rgb,0.16+0.12*patch);
		c *= 1.0-ao;
		if (biome==1 || biome==3 || biome==7 || biome==9) {
			// Luz localizada de los faroles, altares y cristales.
			c += accent.rgb * smoothstep(0.018,0.24,detail.g) * 0.19;
		}
	} else {
		if (biome==0) {
			// Senderos entre helechos. Las copas dejan claros de luz moteada.
			float trail = min(abs(p.y + 3.2*n - 1.6 + sin(p.x*0.22)),abs(p.x + patch*1.8-1.0));
			float dirt = (1.0-smoothstep(0.48,2.9,trail+chip*0.86))*(1.0-smoothstep(0.07,0.93,border));
			vec3 path = mix(vec3(0.28,0.27,0.17),vec3(0.64,0.49,0.26),drift);
			c = mix(c,path,dirt*0.71);
			c += light_tint.rgb*0.055*smoothstep(0.55,0.62,patch+0.18*chip);
			c = scatter(p*1.32,c,0.49+border*0.49+patch*0.24-dirt*0.44,true);
			c = scatter(p*1.9,c,dirt*0.55,false);
		} else if (biome==1) {
			vec2 lanes = abs(mod(p+vec2(8.0),16.0)-8.0);
			float curb = min(lanes.x,lanes.y);
			vec2 grid = vec2((p.x+p.y)*0.70,(p.y-p.x)*0.70);
			if (curb < 2.85) {
				grid = (lanes.x < lanes.y ? p.yx : p) * vec2(0.84,1.55);
				c = mix(c,light_tint.rgb,0.13);
			}
			c = masonry(grid,c,chip);
			float line = paint(curb-2.8,0.14);
			c = mix(c,accent.rgb,line*0.66);
			c *= 1.0-0.35*paint(curb-2.56,0.08);
			c = scatter(p*1.2,c,0.18+border*0.64,false);
		} else if (biome==2) {
			float moss = smoothstep(0.45,0.70,n*0.53+patch*0.41+chip*0.26+border*0.32-0.1);
			vec2 stones = p/vec2(2.42,1.78)+0.029*chip;
			c = masonry(stones,c,chip*2.7-0.87);
			c = mix(c,mix(shade.rgb,accent.rgb,chip*0.76),moss*0.89);
			c = scatter(p*1.23,c,moss*0.84,true);
		} else if (biome==3) {
			c = masonry(vec2(p.x-p.y,p.y+p.x)/3.52,c,chip);
			c = observatory(p,c,patch);
		} else if (biome==4) {
			float sand = p.y*0.56+p.x*0.18+0.95*n+0.11*patch;
			float dune = sin(6.28318*sand);
			c = mix(c,light_tint.rgb,0.16+0.092*dune);
			c *= 0.95 + 0.023*sin(19.0*sand) + 0.056*smoothstep(0.42,0.6,n);
			c = mix(c,shade.rgb,0.098*paint(dune-0.8,0.19)*smoothstep(0.45,0.82,patch));
			// Fragmentos de una antigua calzada semienterrada entre las dunas.
			vec2 road = vec2(p.x*0.92-p.y*0.39, p.y*0.92+p.x*0.39);
			float reach = 1.0-smoothstep(1.7,3.8,abs(mod(road.y+14.0,28.0)-14.0));
			float uncovered = smoothstep(0.40,0.79,n*0.73+patch*0.27+chip*0.13);
			vec3 tile = masonry(road / vec2(2.4,1.4),c*0.89,chip);
			float rim = paint(abs(mod(road.y+14.0,28.0)-14.0)-2.51,0.21);
			tile = mix(tile,accent.rgb,0.64*rim);
			c = mix(c,tile,reach*uncovered*0.8);
			c = scatter(p*1.06,c,0.27+border*0.58,false);
		} else if (biome==5 || biome==6 || biome==7) {
			float wobble = biome==7 ? 0.0 : (biome==5 ? 0.06 : 0.26);
			vec3 f = facets((p + wobble*vec2(chip,patch))*(biome==5 ? 0.22 : 0.38));
			float edge = f.x;
			float depth = clamp(f.z*0.6 - f.y*0.36+0.5,0.0,1.0);
			float seam = paint(edge,0.06);
			if (biome==5) {
				float snow = smoothstep(0.54,0.89,0.49*n+0.28*patch+0.23*chip+border*0.55);
				c = mix(c,light_tint.rgb,0.24*depth);
				c *= 1.0-0.31*paint(edge,0.078);
				c = mix(c,accent.rgb,0.43*paint(edge,0.031)+0.07*band(f.y-f.z,0.04));
				c = mix(c,mix(light_tint.rgb,accent.rgb,chip),snow*0.68);
			} else if (biome==6) {
				float heat = smoothstep(0.32,0.76,n*0.48+patch*0.42+border*0.35);
				float vein = (0.74*seam+0.18*paint(edge,0.27))*heat;
				c *= 0.82+0.27*depth;
				c = mix(c,vec3(0.63,0.145,0.075),0.32*heat+0.19*paint(edge,0.17));
				c = mix(c,accent.rgb,vein*(0.84+0.13*sin(TIME*1.12+p.x*0.3+p.y*0.57)));
			} else {
				float prism = step(abs(f.y),abs(f.z)*0.78);
				c *= 0.80+0.16*prism+0.24*depth;
				c = mix(c,vec3(0.62,0.31,0.74),step(f.z,0.0)*0.17);
				c += accent.rgb*0.24*paint(edge,0.034)*smoothstep(0.22,0.84,n);
			}
			c = scatter(p*1.41,c,0.13+0.41*border,false);
		} else if (biome==8) {
			float bog = n*0.65+patch*0.29+chip*0.12;
			float water = 1.0-smoothstep(0.38,0.49,bog);
			c = mix(c,vec3(0.095,0.29,0.30),water);
			c += accent.rgb * water * 0.18 * band(1.4*p.y+sin(2.0*p.x)*0.25+patch+0.11*TIME,0.104);
			c = mix(c,light_tint.rgb,0.34*paint(bog-0.46,0.027));
			c = scatter(p*1.22,c,(1.0-water)*(0.29+border*0.5+0.25*patch),true);
		} else {
			float colony = 0.6*n+0.32*patch+0.08*chip;
			float hypha = band(3.2*colony,0.07);
			c = mix(c,vec3(0.16,0.46,0.47),smoothstep(0.46,0.76,patch)*0.57);
			c += accent.rgb*hypha*0.10;
			c = scatter(p*1.31,c,0.4+0.4*border,true);
		}
		// El contacto con el muro oscurece la piedra sin pintar una línea de colisión falsa.
		c = mix(c,shade.rgb,0.54*border);
		c *= 0.94 + 0.044*dust + 0.068*chip - (1.0-near)*0.55;
	}
	ALBEDO = c;
	EMISSION = c * 0.60;
}

void light() {
	if (LIGHT_IS_DIRECTIONAL) {
		DIFFUSE_LIGHT += ALBEDO * ATTENUATION * 0.40;
	}
}
