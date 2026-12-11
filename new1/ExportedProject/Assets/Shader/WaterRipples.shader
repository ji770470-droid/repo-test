Shader "WaterRipples" {
	Properties {
		_RippleTex ("RippleTex", 2D) = "white" {}
		_Tiling ("Tiling", Vector) = (0.7,1.31,0,0)
		_TexScrollSpeed ("Tex Scroll Speed", Vector) = (0.1,0.8,0,0)
		_centersoftness ("center softness", Vector) = (-1,1,0,0)
		_outersoftness ("outer softness", Vector) = (0.11,1.02,0,0)
		[RemapSliders] _mastercontrast ("master contrast", Vector) = (0,3,0,0)
		[HDR] _Color ("Color", Vector) = (1,1,1,0)
		[HideInInspector] _texcoord ("", 2D) = "white" {}
		[HideInInspector] __dirty ("", Float) = 1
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
	//CustomEditor "AmplifyShaderEditor.MaterialInspector"
}