Shader "REPO/Truck Halloween Fog" {
	Properties {
		_NoiseTex ("Noise", 2D) = "gray" {}
		_BaseLight ("Base Light", Vector) = (0.32,0.25,0.36,1)
		_GroundHeight ("Ground Height", Float) = -1.2
		_FogHeight ("Fog Height", Float) = 4.5
		_NoiseScale ("Noise Scale", Float) = 0.16
		_NoiseSpeed ("Noise Speed", Float) = 0.35
		_NearFade ("Near Fade", Vector) = (8,18,0,0)
		_LightBoost ("Light Boost", Float) = 3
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