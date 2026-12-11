Shader "Hurtable/Hurtable Fade" {
	Properties {
		_ColorOverlay ("Color Overlay", Vector) = (1,0,0,0)
		_ColorOverlayAmount ("Color Overlay Amount", Range(0, 1)) = 0
		[Header(Albedo)] [SingleLineTexture] [NoScaleOffset] _AlbedoTexture ("Albedo Texture", 2D) = "black" {}
		_AlbedoColor ("Albedo Color", Vector) = (1,1,1,1)
		[Header(Normal)] [SingleLineTexture] [NoScaleOffset] [Normal] _NormalTexture ("Normal Texture", 2D) = "white" {}
		_NormalStrength ("Normal Strength", Range(-5, 5)) = 0
		[Header(Metallic)] [SingleLineTexture] [NoScaleOffset] _MetallicTexture ("Metallic Texture", 2D) = "white" {}
		[Header(Other)] _Metallic ("Metallic", Range(0, 1)) = 0
		[SingleLineTexture] [NoScaleOffset] _SmoothnessTexture ("Smoothness Texture", 2D) = "white" {}
		_Smoothness ("Smoothness", Range(0, 1)) = 0.5
		[Header(Tiling)] _TilingX ("Tiling X", Float) = 1
		_TilingY ("Tiling Y", Float) = 1
		[Header(Offset)] _OffsetX ("Offset X", Float) = 1
		_OffsetY ("Offset Y", Float) = 1
		[Header(Emission)] [SingleLineTexture] [NoScaleOffset] _EmissionTexture ("Emission Texture", 2D) = "white" {}
		[HDR] _EmissionColor ("Emission Color", Vector) = (0,0,0,0)
		[Header(Fresnel)] _FresnelAmount ("Fresnel Amount", Range(0, 1)) = 0
		_FresnelColor ("Fresnel Color", Vector) = (0,0,0,0)
		_FresnelScale ("Fresnel Scale", Float) = 0
		_FresnelPower ("Fresnel Power", Float) = 0
		_FresnelBias ("Fresnel Bias", Float) = 0
		_FresnelEmission ("Fresnel Emission", Range(0, 1)) = 0
		[Header(Other)] [Toggle] _backfaces ("Backfaces", Range(0, 1)) = 1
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