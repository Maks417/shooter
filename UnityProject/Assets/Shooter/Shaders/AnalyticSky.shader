Shader "Shooter/AnalyticSky"
{
 Properties { _Environment("Numeric sky cube",Cube)=""{} _SunDirection("Direction toward the sun",Vector)=(0,1,0,0) _SunColor("Sun colour x intensity",Color)=(0,0,0,0) _Exposure("Sky exposure",Float)=1 }
 SubShader {Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline"}
 Pass {Cull Off ZWrite Off
 HLSLPROGRAM
 #pragma vertex Vert
 #pragma fragment Frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURECUBE(_Environment);SAMPLER(sampler_Environment);
 CBUFFER_START(UnityPerMaterial) float4 _SunDirection; float4 _SunColor; float _Exposure; CBUFFER_END
 struct A{float3 p:POSITION;};struct V{float4 p:SV_POSITION;float3 ray:TEXCOORD0;};
 V Vert(A i){V o;o.p=TransformObjectToHClip(i.p);o.ray=i.p;return o;}
 half4 Frag(V i):SV_Target
 {
  float3 ray=normalize(i.ray);
  // ADR-135: licensed HDRI skies are scaled to the preset brightness; the numeric cube uses 1.
  half3 sky=SAMPLE_TEXTURECUBE_LOD(_Environment,sampler_Environment,ray,0).rgb*_Exposure;
  // ADR-134: an analytic sun per pixel (the 64 px cube cannot hold one). The disc is HDR, so Balanced/High bloom
  // picks it up; Low's LDR target clamps it to white. A two-lobe glow brightens the sky around it.
  float d=dot(ray,_SunDirection.xyz);
  float disc=smoothstep(.99994,.99997,d);
  float glow=pow(saturate(d),900)*.9+pow(saturate(d),48)*.12;
  // Below the horizon the sun is hidden by the ground haze.
  float above=saturate(ray.y*20+.5);
  sky+=_SunColor.rgb*(disc*14+glow)*above;
  return half4(sky,1);
 }
 ENDHLSL
 } }
}
