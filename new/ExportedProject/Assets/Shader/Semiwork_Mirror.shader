Shader "Semiwork/Mirror" {
	Properties {
		_Color ("Tint", Vector) = (1,1,1,1)
		[HideInInspector] _ReflectionTex ("Reflection", 2D) = "black" {}
		[Space] [Header(Surface Distortion)] [Normal] _BumpMap ("Surface Normal", 2D) = "bump" {}
		_DistortStrength ("Distortion Strength", Range(0, 0.2)) = 0
		[Space] [Header(Fresnel Sheen)] _FresnelColor ("Fresnel Tint", Vector) = (1,1,1,1)
		_FresnelStrength ("Fresnel Strength", Range(0, 1)) = 0
		_FresnelPower ("Fresnel Power", Range(1, 8)) = 4
		[Space] [Header(Grime)] _GrimeTex ("Grime (coverage in R)", 2D) = "black" {}
		_GrimeColor ("Grime Color", Vector) = (0.5,0.5,0.5,1)
		_GrimeStrength ("Grime Strength", Range(0, 1)) = 1
		_GrimeDistort ("Grime Adds Distortion", Range(0, 1)) = 0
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

			struct Vertex_Stage_Input
			{
				float4 pos : POSITION;
			};

			struct Vertex_Stage_Output
			{
				float4 pos : SV_POSITION;
			};

			Vertex_Stage_Output vert(Vertex_Stage_Input input)
			{
				Vertex_Stage_Output output;
				output.pos = mul(unity_MatrixVP, mul(unity_ObjectToWorld, input.pos));
				return output;
			}

			float4 _Color;

			float4 frag(Vertex_Stage_Output input) : SV_TARGET
			{
				return _Color; // RGBA
			}

			ENDHLSL
		}
	}
	Fallback "Diffuse"
}