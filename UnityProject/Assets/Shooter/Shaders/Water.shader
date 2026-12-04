Shader "Shooter/Water"
{
 // ADR-141: harbour water. Opaque, code-only: four directional sine waves give an animated normal (no texture), the sky
 // and reflection probe are mirrored with Schlick Fresnel, the sun leaves a glint, and the body colour is lit by sun and
 // sky ambient. Receives the sun's shadow and distance fog; casts no shadow.
 Properties
 {
  // Colour properties are sRGB (linearised in the Linear project): about linear (0.015, 0.035, 0.045) deep and
  // (0.035, 0.075, 0.08) facing. _BaseColor is the facing colour, so generic material code finds a base colour.
  _DeepColor("Deep colour", Color) = (0.125, 0.205, 0.235, 1)
  _BaseColor("Facing colour", Color) = (0.205, 0.305, 0.315, 1)
  _WaveScale("Wave slope", Float) = 0.11
  _WaveSpeed("Wave speed", Float) = 1
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
  Pass
  {
   Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_instancing
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _DeepColor; half4 _BaseColor; float _WaveScale; float _WaveSpeed;
   CBUFFER_END
   float4 _ShooterFogTint; float4 _ShooterHeightFog;
   struct Attributes { float3 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half fogFactor : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };

   Varyings Vert(Attributes input)
   {
    Varyings output = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input); UNITY_TRANSFER_INSTANCE_ID(input, output); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    output.positionWS = TransformObjectToWorld(input.positionOS);
    output.positionCS = TransformWorldToHClip(output.positionWS);
    output.fogFactor = ComputeFogFactor(output.positionCS.z);
    return output;
   }

   // Sum of four directional waves (direction, wavelength in metres, relative amplitude): the slope of the height field.
   float2 WaveSlope(float2 p, float t)
   {
    const float2 d0 = float2(0.8, 0.6), d1 = float2(-0.45, 0.89), d2 = float2(0.97, -0.24), d3 = float2(-0.7, -0.71);
    const float4 wavelength = float4(7.3, 4.1, 2.3, 1.3);
    const float4 amplitude = float4(1.0, 0.7, 0.45, 0.3);
    float4 k = TWO_PI / wavelength;
    float4 w = sqrt(9.81 * k);                       // deep-water dispersion
    float4 phase = float4(dot(d0, p), dot(d1, p), dot(d2, p), dot(d3, p)) * k + w * t;
    float4 c = amplitude * cos(phase);
    return d0 * c.x + d1 * c.y + d2 * c.z + d3 * c.w;
   }

   half4 Frag(Varyings input) : SV_Target
   {
    UNITY_SETUP_INSTANCE_ID(input); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float3 world = input.positionWS;
    float2 slope = WaveSlope(world.xz, _Time.y * _WaveSpeed) * _WaveScale;
    half3 normalWS = normalize(half3(-slope.x, 1.0h, -slope.y));
    half3 viewWS = normalize(GetWorldSpaceViewDir(world));
    half facing = saturate(dot(normalWS, viewWS));
    half fresnel = 0.02h + 0.98h * pow(1.0h - facing, 5.0h);
    half3 reflectWS = reflect(-viewWS, normalWS);
    // Keep reflections above the horizon (the lower hemisphere of a pure-sky HDRI is not water's business).
    reflectWS.y = abs(reflectWS.y);
    half3 environment = GlossyEnvironmentReflection(reflectWS, 0.04h, 1.0h);
    Light sun = GetMainLight(TransformWorldToShadowCoord(world));
    half shadow = sun.shadowAttenuation * sun.distanceAttenuation;
    half3 body = lerp(_DeepColor.rgb, _BaseColor.rgb, facing)
        * (sun.color * (saturate(dot(normalWS, sun.direction)) * shadow * 0.35h) + SampleSH(normalWS));
    half glint = pow(saturate(dot(reflectWS, sun.direction)), 600.0h) * 8.0h;
    half3 color = lerp(body, environment, fresnel) + sun.color * glint * shadow;
    color = MixFog(color, input.fogFactor);
    // Same height haze as the map surfaces (MapSurface), so water and quay fade together.
    float heightDensity = _ShooterHeightFog.x * exp(-max(0, world.y) * _ShooterHeightFog.y);
    float heightFog = saturate(1 - exp(-distance(world, _WorldSpaceCameraPos) * heightDensity));
    color = lerp(color, _ShooterFogTint.rgb, heightFog * 0.22);
    return half4(color, 1);
   }
   ENDHLSL
  }
  // ADR-154: depth-only pass, so the water is in the depth prepass when depth priming is on (the forward pass then
  // tests Equal and a surface without this pass would not draw). Same vertex position as the forward pass.
  Pass
  {
   Name "DepthOnly" Tags { "LightMode"="DepthOnly" }
   ZWrite On ColorMask R
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex DepthVert
   #pragma fragment DepthFrag
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _DeepColor; half4 _BaseColor; float _WaveScale; float _WaveSpeed;
   CBUFFER_END
   struct Attributes { float3 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct Varyings { float4 positionCS : SV_POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
   Varyings DepthVert(Attributes input)
   {
    Varyings output = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input); UNITY_TRANSFER_INSTANCE_ID(input, output); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    output.positionCS = TransformWorldToHClip(TransformObjectToWorld(input.positionOS));
    return output;
   }
   half DepthFrag(Varyings input) : SV_Target { return input.positionCS.z; }
   ENDHLSL
  }
 }
}
