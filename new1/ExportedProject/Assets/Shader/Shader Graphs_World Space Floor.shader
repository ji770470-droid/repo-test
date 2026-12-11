Shader "Shader Graphs/World Space Floor" {
	Properties {
		[NoScaleOffset] _Albedo ("Albedo", 2D) = "white" {}
		_Tint_Color ("Tint Color", Vector) = (0,0,0,1)
		_Tint_Mix ("Tint Mix", Range(0, 1)) = 0
		_Tiling ("Tiling", Vector) = (0.25,0.25,0,0)
		[NoScaleOffset] _Normal ("Normal", 2D) = "white" {}
		_NormalStrength ("NormalStrength", Float) = 1
		[NoScaleOffset] _Metallic ("Metallic", 2D) = "black" {}
		_Smoothness ("Smoothness", Float) = 0.5
		_RotationDegrees ("RotationDegrees", Range(0, 360)) = 0
		[HideInInspector] _BUILTIN_QueueOffset ("Float", Float) = 0
		[HideInInspector] _BUILTIN_QueueControl ("Float", Float) = -1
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
	Fallback "Hidden/Shader Graph/FallbackError"
	//CustomEditor "UnityEditor.ShaderGraph.GenericShaderGraphMaterialGUI"
}