#ifndef BREACH_ARCANE_COMMON_INCLUDED
#define BREACH_ARCANE_COMMON_INCLUDED

// Shared helpers for the Arcane-style look: value noise for painterly light
// terminators, and the screen-space print screens (halftone dots, cross hatch)
// used by the full screen pass.

float BreachHash13(float3 p)
{
    p = frac(p * 0.1031);
    p += dot(p, p.yzx + 33.33);
    return frac((p.x + p.y) * p.z);
}

float BreachHash12(float2 p)
{
    float3 p3 = frac(p.xyx * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

// Trilinear value noise in [0,1]. Used to break up the light terminator so the
// cel band edge reads as a brush stroke instead of a clean mathematical curve.
float BreachValueNoise(float3 p)
{
    float3 cell = floor(p);
    float3 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);

    float n000 = BreachHash13(cell + float3(0, 0, 0));
    float n100 = BreachHash13(cell + float3(1, 0, 0));
    float n010 = BreachHash13(cell + float3(0, 1, 0));
    float n110 = BreachHash13(cell + float3(1, 1, 0));
    float n001 = BreachHash13(cell + float3(0, 0, 1));
    float n101 = BreachHash13(cell + float3(1, 0, 1));
    float n011 = BreachHash13(cell + float3(0, 1, 1));
    float n111 = BreachHash13(cell + float3(1, 1, 1));

    float x00 = lerp(n000, n100, f.x);
    float x10 = lerp(n010, n110, f.x);
    float x01 = lerp(n001, n101, f.x);
    float x11 = lerp(n011, n111, f.x);

    return lerp(lerp(x00, x10, f.y), lerp(x01, x11, f.y), f.z);
}

// Two octaves is enough to read as hand painted without turning into fizz.
float BreachPainterlyNoise(float3 p)
{
    return BreachValueNoise(p) * 0.65 + BreachValueNoise(p * 2.17) * 0.35;
}

// Descending smoothstep. HLSL leaves smoothstep undefined when min >= max, so
// the "darker means more" ramps are written out explicitly.
float BreachFalloff(float high, float low, float x)
{
    float t = saturate((high - x) / max(high - low, 1e-4));
    return t * t * (3.0 - 2.0 * t);
}

// Snaps a 0..1 mask toward 0 or 1. Comic linework is solid ink, not a gradient;
// partial coverage over a whole surface is what reads as a blurry grey wash.
float BreachHarden(float mask, float hardness)
{
    const float pivot = 0.35;
    float width = lerp(pivot, 0.03, saturate(hardness));
    return smoothstep(pivot - width, pivot + width, mask);
}

// Quantises albedo into flat painted steps so photographic source textures stop
// reading as film. steps <= 1 leaves the colour untouched.
half3 BreachPosterise(half3 color, float steps)
{
    if (steps < 1.5)
    {
        return color;
    }

    float levels = steps - 1.0;
    return floor(saturate(color) * levels + 0.5) / levels;
}

float2 BreachRotate(float2 p, float degrees)
{
    float radians = degrees * 0.01745329;
    float s = sin(radians);
    float c = cos(radians);
    return float2(p.x * c - p.y * s, p.x * s + p.y * c);
}

// Classic Ben-Day dot screen. shade is 0 in the lights and 1 in the darks, so
// the dot grows as the tone deepens. Returns coverage in [0,1].
float BreachHalftone(float2 pixelPos, float cellSize, float angle, float shade)
{
    float2 rotated = BreachRotate(pixelPos, angle);
    float2 cell = frac(rotated / max(cellSize, 1.0)) - 0.5;
    float dist = length(cell) * 2.0;
    float radius = shade * 1.05;
    // Cell size drives the softness so the dots stay anti-aliased at any scale.
    float softness = 2.0 / max(cellSize, 1.0) + 0.08;
    return 1.0 - smoothstep(radius - softness, radius + softness, dist);
}

// Single family of parallel ink strokes. Returns coverage in [0,1].
float BreachHatch(float2 pixelPos, float spacing, float angle, float width)
{
    float2 rotated = BreachRotate(pixelPos, angle);
    float stroke = abs(frac(rotated.y / max(spacing, 1.0)) - 0.5) * 2.0;
    float softness = 1.5 / max(spacing, 1.0) + 0.06;
    return 1.0 - smoothstep(width, width + softness, stroke);
}

#endif
