Shader "Water" {
	Properties {
		_DiscortScale ("DiscortScale", Float) = 1
		_Scale ("Scale", Float) = 1
		[SingleLineTexture] _Distort ("Distort", 2D) = "white" {}
		[SingleLineTexture] _Tex ("Tex", 2D) = "white" {}
		_DistortScroll ("DistortScroll", Vector) = (0,0,0,0)
		_Scroll ("Scroll", Vector) = (0,0,0,0)
		_DistortStr ("DistortStr", Float) = 0
		[HDR] _Color1 ("Color 1", Vector) = (0,0,0,0)
		[HDR] _Color2 ("Color 2", Vector) = (1,1,1,0)
		[HDR] _EdgeColor ("EdgeColor", Vector) = (0,0,0,0)
		_EdgeWidth ("EdgeWidth", Float) = 0.2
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