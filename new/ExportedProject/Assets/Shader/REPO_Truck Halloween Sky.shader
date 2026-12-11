Shader "REPO/Truck Halloween Sky" {
	Properties {
		_MoonTex ("Moon", 2D) = "white" {}
		_NoiseTex ("Cloud Noise", 2D) = "gray" {}
		_MoonDirection ("Moon Direction", Vector) = (0.94,0.25,0.3,0)
		_MoonSize ("Moon Size", Float) = 0.11
		_MoonColor ("Moon Color", Vector) = (0.9,0.5,0.48,1)
		_SkyTopColor ("Sky Top", Vector) = (0.05,0.006,0.016,1)
		_SkyColor ("Sky", Vector) = (0.2,0.012,0.03,1)
		_GlowColor ("Moon Glow", Vector) = (0.62,0.06,0.08,1)
		_HorizonColor ("Horizon", Vector) = (0.55,0.08,0.17,1)
		_CloudDarkColor ("Cloud Shadow", Vector) = (0.05,0.004,0.014,1)
		_TreeColor ("Trees", Vector) = (0.06,0.02,0.05,1)
		_MistColor ("Mist", Vector) = (0.36,0.1,0.22,1)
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