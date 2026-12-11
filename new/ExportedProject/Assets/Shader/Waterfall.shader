Shader "Waterfall" {
	Properties {
		[SingleLineTexture] _Tex ("Tex", 2D) = "white" {}
		[SingleLineTexture] _Distort ("Distort", 2D) = "white" {}
		[HDR] _Color1 ("Color 1", Vector) = (0,0,0,0)
		[HDR] _Color2 ("Color 2", Vector) = (1,1,1,0)
		_Scale ("Scale", Vector) = (0.5,1,0,0)
		_Scroll ("Scroll", Vector) = (0,0,0,0)
		_DiscortScale ("DiscortScale", Float) = 1
		_DistortStr ("DistortStr", Float) = 0
		_DistortScroll ("DistortScroll", Vector) = (0,0,0,0)
		[HDR] _EdgeColor ("EdgeColor", Vector) = (0,0,0,0)
		_EdgeWidth ("EdgeWidth", Float) = 0.2
		_Cutoff ("Mask Clip Value", Float) = 0.5
		[RemapSliders] _waterfallEdgeContrast ("waterfallEdgeContrast", Vector) = (0,1,0,0)
		_edgeMaskStrength ("edgeMaskStrength", Float) = 2
		[RemapSliders] _FoamContrast ("FoamContrast", Vector) = (0,1,0,0)
		_FoamTexture ("FoamTexture", 2D) = "white" {}
		[HDR] _foamColor ("foamColor", Vector) = (1,1,1,0)
		_FoamScale ("Foam Scale", Float) = 2
		_FoamTiling ("FoamTiling", Vector) = (0.5,1,0,0)
		_FoamScrolling ("FoamScrolling", Vector) = (0,-0.1,0,0)
		_FoamHeight ("FoamHeight", Vector) = (1,0.5,0,0)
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
	//CustomEditor "AmplifyShaderEditor.MaterialInspector"
}