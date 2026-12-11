Shader "Semiwork/SemiTentacle Cocoon" {
	Properties {
		_MainTex ("Texture", 2D) = "white" {}
		_Color ("Color", Vector) = (1,1,1,1)
		_TongueShadowColor ("Shadow Color", Vector) = (0.14,0.04,0.22,1)
		_Glossiness ("Smoothness", Range(0, 1)) = 0.35
		_Metallic ("Metallic", Range(0, 1)) = 0
		_WrapAmount ("Wrap Amount", Range(0, 1)) = 0
		_Wobble ("Wobble", Range(0, 0.05)) = 0.006
		_EdgeWidth ("Edge Width", Range(0.001, 0.2)) = 0.04
		_TubeThickness ("Tube Thickness", Float) = 0.05
		[HideInInspector] _CocoonScale ("Cocoon Scale", Vector) = (1,1,1,0)
		_DeformAmount ("Deform Amount", Range(0, 1)) = 0.45
		_DeformLimit ("Deform Limit", Float) = 0.3
	}
	//DummyShaderTextExporter
	SubShader{
		Tags { "RenderType"="Opaque" }
		LOD 200

		Pass
		{
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag

			float4x4 unity_ObjectToWorld;
			float4x4 unity_MatrixVP;
			float4 _MainTex_ST;

			struct Vertex_Stage_Input
			{
				float4 pos : POSITION;
				float2 uv : TEXCOORD0;
			};

			struct Vertex_Stage_Output
			{
				float2 uv : TEXCOORD0;
				float4 pos : SV_POSITION;
			};

			Vertex_Stage_Output vert(Vertex_Stage_Input input)
			{
				Vertex_Stage_Output output;
				output.uv = (input.uv.xy * _MainTex_ST.xy) + _MainTex_ST.zw;
				output.pos = mul(unity_MatrixVP, mul(unity_ObjectToWorld, input.pos));
				return output;
			}

			Texture2D<float4> _MainTex;
			SamplerState sampler_MainTex;
			float4 _Color;

			struct Fragment_Stage_Input
			{
				float2 uv : TEXCOORD0;
			};

			float4 frag(Fragment_Stage_Input input) : SV_TARGET
			{
				return _MainTex.Sample(sampler_MainTex, input.uv.xy) * _Color;
			}

			ENDHLSL
		}
	}
	Fallback "Diffuse"
}