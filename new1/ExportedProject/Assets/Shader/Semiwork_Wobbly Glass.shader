Shader "Semiwork/Wobbly Glass" {
	Properties {
		[Header(Albedo)] [SingleLineTexture] [NoScaleOffset] _AlbedoTexture ("Albedo Texture", 2D) = "white" {}
		_AlbedoColor ("Albedo Color", Vector) = (1,1,1,1)
		_TextureBlend ("Texture Blend", Range(0, 1)) = 0
		[Header(Normal)] [SingleLineTexture] [NoScaleOffset] [Normal] _NormalTexture ("Normal Texture", 2D) = "bump" {}
		_NormalStrength ("Normal Strength", Range(-5, 5)) = 1
		[Header(Glass)] _Transparency ("Transparency", Range(0, 1)) = 0.8
		_Thickness ("Thickness", Range(0, 1)) = 0.25
		[Header(Grime)] [Toggle(_GRIME_ON)] _GrimeOn ("Grime", Float) = 0
		[SingleLineTexture] [NoScaleOffset] _GrimeTexture ("Grime Texture (mask in R)", 2D) = "black" {}
		_GrimeColor ("Grime Color", Vector) = (0.25,0.22,0.18,1)
		_GrimeAmount ("Grime Amount", Range(0, 1)) = 0.5
		[Header(Tiling)] _TilingX ("Tiling X", Float) = 1
		_TilingY ("Tiling Y", Float) = 1
		[Header(Offset)] _OffsetX ("Offset X", Float) = 0
		_OffsetY ("Offset Y", Float) = 0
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
}