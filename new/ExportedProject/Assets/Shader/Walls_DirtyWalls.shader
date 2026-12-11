Shader "Walls/DirtyWalls" {
	Properties {
		_Tint_Wall ("Tint_Wall", Vector) = (1,1,1,1)
		_Color_Dirt ("Color_Dirt", Vector) = (1,1,1,1)
		_Color_Cracks ("Color_Cracks", Vector) = (0,0,0,0)
		_Color_Variation ("Color_Variation", Vector) = (1,1,1,1)
		[RemapSliders] _VariationRemap ("VariationRemap", Vector) = (0,1,0,0)
		_Wall ("Wall", 2D) = "white" {}
		_Details ("Details", 2D) = "white" {}
		_Scale_Wall ("Scale_Wall", Float) = 1
		_Scale_Detail ("Scale_Detail", Float) = 1
		_DetailShape ("DetailShape", Float) = 0.5
		[RemapSliders] _Remap ("Remap", Vector) = (0,1,0,0)
		[RemapSliders] _Remap2 ("Remap2", Vector) = (0,1,0,0)
		_Remap1Remap2 ("Remap1<->Remap2", Range(0, 1)) = 0.5
		_DirtStr ("DirtStr", Range(0, 1)) = 1
		_DirtOffset ("DirtOffset", Float) = 0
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