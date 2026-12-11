Shader "Semiwork/Cube of Knowledge Activated" {
	Properties {
		_Color ("Color", Vector) = (1,1,1,1)
		_MainTex ("Albedo", 2D) = "white" {}
		_Glossiness ("Smoothness", Range(0, 1)) = 0.5
		_EmissionMap ("Emission", 2D) = "black" {}
		[HDR] _EmissionColor ("Emission Color", Vector) = (1,1,0,1)
		[HDR] _ActiveEmissionColor ("Active Emission Color", Vector) = (6,1.6,0.08,1)
		[HDR] _AwakenedEmissionColor ("Awakened Emission Color", Vector) = (10,2.4,0.08,1)
		_InactiveEmissionStrength ("Inactive Emission Strength", Float) = 0.45
		_ActiveEmissionStrength ("Active Emission Strength", Float) = 4
		_AwakenedEmissionStrength ("Awakened Emission Strength", Float) = 8
		_SideActivationA ("Side Activation A", Vector) = (0,0,0,0)
		_SideActivationB ("Side Activation B", Vector) = (0,0,0,0)
		_SideHotA ("Side Hot A", Vector) = (0,0,0,0)
		_SideHotB ("Side Hot B", Vector) = (0,0,0,0)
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