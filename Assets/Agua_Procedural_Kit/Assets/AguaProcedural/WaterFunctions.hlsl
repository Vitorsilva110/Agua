#ifndef AGUA_PROCEDURAL_WATER_FUNCTIONS_INCLUDED
#define AGUA_PROCEDURAL_WATER_FUNCTIONS_INCLUDED

// Funcoes para Custom Function Nodes do Shader Graph (URP).
// Nenhuma textura ou imagem externa e utilizada.

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ShaderVariablesFunctions.hlsl"

// Ligue Position (Object), Time e a propriedade Amplitude.
// Ligue OutPosition ao bloco Position do contexto Vertex.
void WaterVertex_float(float3 PositionOS, float Time, float Amplitude, out float3 OutPosition)
{
    float2 p = PositionOS.xz;

    float waveA = sin(p.x * 0.78 + Time * 1.25) * 0.18;
    float waveB = cos(p.y * 0.66 - Time * 0.95) * 0.13;
    float waveC = sin((p.x + p.y) * 0.43 + Time * 0.72) * 0.09;

    OutPosition = PositionOS;
    OutPosition.y += (waveA + waveB + waveC) * Amplitude;
}

// Ligue Position (World), Screen Position (Default), Time e as propriedades
// RefractionStrength, CausticsStrength, FoamStrength, DeepColor e ShallowColor.
// Ligue Color a Base Color e Alpha a Alpha do contexto Fragment.
void WaterFragment_float(
    float3 PositionWS,
    float4 ScreenPosition,
    float Time,
    float RefractionStrength,
    float CausticsStrength,
    float FoamStrength,
    float4 DeepColor,
    float4 ShallowColor,
    out float3 Color,
    out float Alpha)
{
    float2 screenUV = saturate(ScreenPosition.xy);

    // Pequena distorcao da imagem que esta atras da agua.
    float rippleX = sin(PositionWS.x * 1.75 + Time * 1.25);
    float rippleY = cos(PositionWS.z * 1.55 - Time * 1.05);
    float2 distortedUV = saturate(screenUV + float2(rippleX, rippleY) * RefractionStrength);
    float3 sceneColor = SampleSceneColor(distortedUV);

    // Variacao de cor criada matematicamente.
    float broadWave = sin((PositionWS.x + PositionWS.z) * 0.62 + Time * 0.62);
    float detailWave = sin(PositionWS.x * 1.9 + Time * 1.15) * cos(PositionWS.z * 1.7 - Time * 0.92);
    float shallowMask = saturate(0.52 + broadWave * 0.22 + detailWave * 0.13);
    float3 waterColor = lerp(DeepColor.rgb, ShallowColor.rgb, shallowMask);

    // Causticas estilizadas: padrao de luz procedural, sem textura externa.
    float2 c = PositionWS.xz * 1.35;
    float causticA = sin(c.x * 5.4 + sin(c.y * 3.8 + Time * 1.15));
    float causticB = cos(c.y * 5.1 - sin(c.x * 3.5 - Time * 0.9));
    float causticC = sin((c.x + c.y) * 3.1 + Time * 0.75);
    float causticPattern = saturate(0.5 + 0.5 * (causticA * causticB * causticC));
    float caustics = pow(causticPattern, 5.0) * CausticsStrength;
    waterColor += caustics * float3(0.22, 0.55, 0.68);

    // Espuma no topo das ondas (usa o mesmo movimento da funcao de vertices).
    float waveSum =
        sin(PositionWS.x * 0.78 + Time * 1.25) +
        cos(PositionWS.z * 0.66 - Time * 0.95) +
        sin((PositionWS.x + PositionWS.z) * 0.43 + Time * 0.72);
    float crestFoam = smoothstep(1.18, 2.05, waveSum) * FoamStrength;

    // Espuma de intersecao: compara a profundidade da cena com a da superficie.
    // Requer Depth Texture ativada na URP e na Camera.
    float rawDepth = SampleSceneDepth(screenUV);
    float sceneEyeDepth = LinearEyeDepth(rawDepth, _ZBufferParams);
    float waterEyeDepth = -TransformWorldToView(PositionWS).z;
    float depthDifference = abs(sceneEyeDepth - waterEyeDepth);
    float intersectionFoam = 1.0 - smoothstep(0.025, 0.24, depthDifference);
    intersectionFoam *= FoamStrength;

    float foam = saturate(max(crestFoam, intersectionFoam));

    // A amostra da cena produz o efeito de refracao sem usar imagens externas.
    waterColor = lerp(waterColor, sceneColor, 0.24);
    waterColor = lerp(waterColor, float3(0.90, 0.98, 1.0), foam);

    Color = waterColor;
    Alpha = lerp(0.82, 0.96, foam);
}

#endif
