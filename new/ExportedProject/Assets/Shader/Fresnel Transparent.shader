Shader "Fresnel Transparent" {
	Properties {
		_BaseColor ("Base Color", Vector) = (0,0.9529412,1,0.3490196)
		[HDR] _EmissionColor ("Emission Color", Vector) = (0,0,0,1)
		_Smoothness ("Smoothness", Float) = 1
		_Metallic ("Metallic", Float) = 0
		[Header(Fresnel)] _FresnelBias ("Fresnel Bias", Float) = 0
		_FresnelScale ("Fresnel Scale", Float) = 5
		_FresnelPower ("Fresnel Power", Float) = 4
		_FresnelColor ("Fresnel Color", Vector) = (0,0.9882353,1,0.4470588)
		[HDR] _FresnelEmissionColor ("Fresnel Emission Color", Vector) = (0,0,0,1)
		[HideInInspector] __dirty ("", Float) = 1
	}
	//DummyShaderTextExporter
	SubShader{
		Tags { "RenderType" = "Opaque" }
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

			float4 frag(Vertex_Stage_Output input) : SV_TARGET
			{
				return float4(1.0, 1.0, 1.0, 1.0); // RGBA
			}

			ENDHLSL
		}
	}
	Fallback "Diffuse"
	//CustomEditor "ASEMaterialInspector"
}