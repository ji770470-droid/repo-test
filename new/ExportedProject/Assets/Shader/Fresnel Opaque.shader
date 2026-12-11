Shader "Fresnel Opaque" {
	Properties {
		[SingleLineTexture] _BaseTexture ("Base Texture", 2D) = "black" {}
		_BaseColor ("Base Color", Vector) = (1,1,1,1)
		[Header(Metallic)] [SingleLineTexture] [NoScaleOffset] _MetallicTexture ("Metallic Texture", 2D) = "white" {}
		_Metallic ("Metallic", Range(0, 1)) = 0
		[Header(Smoothness)] [SingleLineTexture] [NoScaleOffset] _SmoothnessTexture ("Smoothness Texture", 2D) = "white" {}
		_Smoothness ("Smoothness", Range(0, 1)) = 0.5
		[Header(Normal)] [SingleLineTexture] [NoScaleOffset] [Normal] _NormalTexture ("Normal Texture", 2D) = "white" {}
		_NormalStrength ("Normal Strength", Range(-5, 5)) = 0
		[Header(Emission)] [SingleLineTexture] _EmissionTexture ("Emission Texture", 2D) = "black" {}
		[HDR] _EmissionColor ("Emission Color", Vector) = (0,0,0,1)
		[Header(Fresnel)] _FresnelBias ("Fresnel Bias", Float) = 0
		_FresnelScale ("Fresnel Scale", Float) = 5
		_FresnelPower ("Fresnel Power", Float) = 4
		_FresnelColor ("Fresnel Color", Vector) = (1,1,1,0.1960784)
		[HDR] _FresnelEmissionColor ("Fresnel Emission Color", Vector) = (0,0,0,1)
		[Header(Tiling)] _TilingX ("Tiling X", Float) = 1
		_TilingY ("Tiling Y", Float) = 1
		[Header(Offset)] _OffsetX ("Offset X", Float) = 1
		_OffsetY ("Offset Y", Float) = 1
		[HideInInspector] _texcoord ("", 2D) = "white" {}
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