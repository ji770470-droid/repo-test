Shader "SemiWork/Mega Semibot Eyes" {
	Properties {
		[Header(Sclera)] _ScleraColor ("Sclera Color", Vector) = (0.03,0.03,0.03,1)
		_ScleraMetallic ("Sclera Metallic", Range(0, 1)) = 0.35
		_ScleraSmoothness ("Sclera Smoothness", Range(0, 1)) = 0.45
		[Header(Grime)] [Toggle(_GRIME_ON)] _GrimeOn ("Grime On", Float) = 1
		[NoScaleOffset] _GrimeTexture ("Grime Texture (tiled)", 2D) = "gray" {}
		_GrimeColor ("Grime Color", Vector) = (0.4,0.35,0.3,1)
		_GrimeTiling ("Grime Tiling", Float) = 6
		_GrimeAmount ("Grime Amount", Range(0, 1)) = 0.5
		_GrimeSmoothnessDampen ("Grime Smoothness Dampen", Range(0, 1)) = 0.6
		_GrimeMetallicDampen ("Grime Metallic Dampen", Range(0, 1)) = 0.4
		_GrimeShift ("Grime Shift (per eye, set by code)", Vector) = (0,0,0,0)
		[Header(Detail Bump)] [Toggle(_DETAILBUMP_ON)] _DetailBumpOn ("Detail Bump On", Float) = 1
		[NoScaleOffset] [Normal] _DetailBumpTexture ("Detail Bump Texture (tiled)", 2D) = "bump" {}
		_DetailBumpTiling ("Detail Bump Tiling", Float) = 6
		_DetailBumpStrength ("Detail Bump Strength", Range(0, 4)) = 1
		[Header(Iris)] _EyeColor ("Eye Color", Vector) = (0,1,0.2,1)
		_IrisSize ("Iris Size (tube opening)", Range(0.05, 1)) = 0.55
		_IrisGlow ("Iris Glow", Range(0, 10)) = 2
		_IrisSmoothness ("Iris Smoothness", Range(0, 1)) = 0.9
		_IrisEdgeSoftness ("Iris Edge Softness", Range(0.01, 0.5)) = 0.06
		_IrisRimIntensity ("Iris Rim Intensity", Range(0, 4)) = 1.5
		_IrisFiberIntensity ("Blade Brush Intensity", Range(0, 1)) = 0.35
		_IrisFiberScale ("Blade Brush Scale", Float) = 7
		[Header(Aperture Blades)] _ApertureSize ("Aperture Size", Range(0.02, 1)) = 0.4
		_ApertureEdgeSoftness ("Aperture Edge Softness", Range(0.01, 0.5)) = 0.06
		_ApertureHeatBleed ("Aperture Heat Bleed", Range(0, 1)) = 0.35
		_BladeCount ("Blade Count", Range(3, 16)) = 8
		_BladeTwist ("Blade Twist", Range(-3, 3)) = 1
		_BladeColor ("Blade Color", Vector) = (0.1,0.1,0.1,1)
		_BladeShadeIntensity ("Blade Shade Intensity", Range(0, 1)) = 0.5
		_BladeSeamWidth ("Blade Seam Width", Range(0.01, 0.3)) = 0.08
		[Header(Iris Mount)] [Toggle(_MOUNT_ON)] _MountOn ("Iris Mount On", Float) = 1
		[NoScaleOffset] _MountTexture ("Mount Texture (wraps around iris)", 2D) = "gray" {}
		[NoScaleOffset] [Normal] _MountBumpTexture ("Mount Bump (wraps around iris)", 2D) = "bump" {}
		_MountColor ("Mount Color", Vector) = (1,1,1,1)
		_MountWidth ("Mount Width", Range(0.05, 1.5)) = 0.45
		_MountRepeats ("Mount Repeats (keep integer)", Float) = 12
		_MountEdgeSoftness ("Mount Edge Softness", Range(0.01, 0.3)) = 0.05
		_MountBumpStrength ("Mount Bump Strength", Range(0, 4)) = 1
		_MountMetallic ("Mount Metallic", Range(0, 1)) = 0.6
		_MountSmoothness ("Mount Smoothness", Range(0, 1)) = 0.5
		[Header(Tube)] _TubeColor ("Tube Color", Vector) = (0.02,0.02,0.02,1)
		_TubeGrooveCount ("Tube Groove Count", Float) = 8
		_TubeGrooveIntensity ("Tube Groove Intensity", Range(0, 1)) = 0.4
		_IrisDepth ("Tube Depth", Range(0, 0.6)) = 0.25
		_FireDepth ("Fire Depth (below blades)", Range(0, 1)) = 0.35
		[Header(Fire)] [HDR] _FireColor ("Fire Color", Vector) = (1,0.35,0.05,1)
		_FireIntensity ("Fire Intensity", Range(0, 10)) = 2
		_FireScale ("Fire Scale", Float) = 3
		_FireSpeed ("Fire Speed", Float) = 0.6
		_FireSharpness ("Fire Sharpness", Range(1, 8)) = 2.5
		[Header(Orientation)] _IrisForward ("Iris Forward (local)", Vector) = (0,0,1,0)
		[Toggle(_IRISORIENTATION_ON)] _IrisOrientationOn ("Custom Iris Orientation On", Float) = 0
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
}