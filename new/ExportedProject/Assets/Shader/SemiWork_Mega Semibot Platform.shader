Shader "SemiWork/Mega Semibot Platform" {
	Properties {
		[Header(Albedo)] [NoScaleOffset] _AlbedoTexture ("Albedo Texture", 2D) = "white" {}
		_AlbedoColor ("Albedo Color", Vector) = (1,1,1,0)
		[Header(Normal)] [NoScaleOffset] [Normal] _NormalTexture ("Normal Texture", 2D) = "bump" {}
		_NormalStrength ("Normal Strength", Range(-5, 5)) = 1
		[Header(Metallic)] [NoScaleOffset] _MetallicTexture ("Metallic Texture", 2D) = "white" {}
		[Toggle(_METALLICMAP_ON)] _MetallicMapOn ("Metallic Texture On", Float) = 0
		_Metallic ("Metallic", Range(0, 1)) = 0
		[Header(Smoothness)] [NoScaleOffset] _SmoothnessTexture ("Smoothness Texture", 2D) = "white" {}
		[Toggle(_SMOOTHNESSMAP_ON)] _SmoothnessMapOn ("Smoothness Texture On", Float) = 0
		_Smoothness ("Smoothness", Range(0, 1)) = 0.5
		[Header(Tiling)] _TilingX ("Tiling X (repeats per meter)", Float) = 0.5
		_TilingY ("Tiling Y (repeats per meter)", Float) = 0.5
		[Header(Offset)] _OffsetX ("Offset X", Float) = 0
		_OffsetY ("Offset Y", Float) = 0
		[Header(Cylinder)] _MeshRadius ("Mesh Radius (0.5 for unity cylinder)", Float) = 0.5
		_MeshHalfHeight ("Mesh Half Height (1 for unity cylinder)", Float) = 1
		_MeshSegments ("Mesh Segments (20 for unity cylinder)", Float) = 20
		[Header(Emission)] [NoScaleOffset] _EmissionTexture ("Emission Texture", 2D) = "white" {}
		[Toggle(_EMISSIONMAP_ON)] _EmissionMapOn ("Emission Texture On", Float) = 0
		[HDR] _EmissionColor ("Emission Color", Vector) = (0,0,0,1)
		[Header(Fresnel)] _FresnelAmount ("Fresnel Amount", Range(0, 1)) = 0
		_FresnelScale ("Fresnel Scale", Float) = 0
		_FresnelPower ("Fresnel Power", Float) = 1
		_FresnelBias ("Fresnel Bias", Float) = 0
		_FresnelColor ("Fresnel Color", Vector) = (0,0,0,0)
		_FresnelEmission ("Fresnel Emission", Range(0, 1)) = 0
		[Header(Edge)] [Toggle(_EDGE_ON)] _EdgeOn ("Edge On", Float) = 1
		[NoScaleOffset] _EdgeTexture ("Edge Texture (wraps the rim)", 2D) = "gray" {}
		[NoScaleOffset] [Normal] _EdgeBumpTexture ("Edge Bump (wraps the rim)", 2D) = "bump" {}
		_EdgeColor ("Edge Color", Vector) = (1,1,1,1)
		_EdgeTopWidth ("Edge Top Width (m)", Float) = 0.3
		_EdgeSideHeight ("Edge Side Height (m)", Float) = 0.25
		_EdgeRepeats ("Edge Repeats (keep integer)", Float) = 24
		_EdgeInnerSoftness ("Edge Inner Softness", Range(0.01, 1)) = 0.25
		_EdgeSeatShadow ("Edge Seat Shadow", Range(0, 1)) = 0.45
		_EdgeBumpStrength ("Edge Bump Strength", Range(0, 4)) = 1
		_EdgeMetallic ("Edge Metallic", Range(0, 1)) = 0.7
		_EdgeSmoothness ("Edge Smoothness", Range(0, 1)) = 0.45
		_EdgeWearColor ("Edge Wear Color", Vector) = (0.8,0.78,0.72,1)
		_EdgeWearWidth ("Edge Wear Width (m)", Float) = 0.04
		_EdgeWearAmount ("Edge Wear Amount", Range(0, 1)) = 0.6
		[Header(Grime)] [Toggle(_GRIME_ON)] _GrimeOn ("Grime On", Float) = 0
		[NoScaleOffset] _GrimeTexture ("Grime Texture (tiled)", 2D) = "gray" {}
		[NoScaleOffset] _GrimeMask ("Grime Mask (mesh uv, white = grimy)", 2D) = "white" {}
		[Toggle(_GRIMEMASK_ON)] _GrimeMaskOn ("Grime Mask On", Float) = 0
		_GrimeColor ("Grime Color", Vector) = (0.4,0.35,0.3,1)
		_GrimeTiling ("Grime Tiling", Float) = 8
		_GrimeAmount ("Grime Amount", Range(0, 1)) = 0.5
		_GrimeSmoothnessDampen ("Grime Smoothness Dampen", Range(0, 1)) = 0.6
		_GrimeMetallicDampen ("Grime Metallic Dampen", Range(0, 1)) = 0.4
		[Header(Detail Bump)] [Toggle(_DETAILBUMP_ON)] _DetailBumpOn ("Detail Bump On", Float) = 0
		[NoScaleOffset] [Normal] _DetailBumpTexture ("Detail Bump Texture (tiled)", 2D) = "bump" {}
		_DetailBumpTiling ("Detail Bump Tiling", Float) = 12
		_DetailBumpStrength ("Detail Bump Strength", Range(0, 4)) = 1
		[Header(Macro Variation)] [Toggle(_MACRO_ON)] _MacroOn ("Macro Variation On", Float) = 0
		[NoScaleOffset] _MacroTexture ("Macro Variation Texture (low tiling)", 2D) = "gray" {}
		_MacroTiling ("Macro Tiling", Float) = 0.3
		_MacroAmount ("Macro Amount", Range(0, 1)) = 0.3
		[Header(Foliage)] [Toggle(_FOLIAGE_ON)] _FoliageOn ("Foliage On (needs foliage spheres)", Float) = 0
		[NoScaleOffset] _FoliageBakedMask ("Foliage Baked Mask (bake button on the bot)", 2D) = "black" {}
		[NoScaleOffset] _FoliageTexture ("Foliage Texture (tiled)", 2D) = "gray" {}
		[NoScaleOffset] [Normal] _FoliageBumpTexture ("Foliage Bump (tiled)", 2D) = "bump" {}
		_FoliageColor ("Foliage Color", Vector) = (0.32,0.45,0.18,1)
		_FoliageTiling ("Foliage Tiling", Float) = 3
		_FoliageBumpStrength ("Foliage Bump Strength", Range(0, 4)) = 1
		_FoliageUpFavor ("Foliage Up Favor", Range(0, 1)) = 0.5
		_RustColor ("Rust Color", Vector) = (0.45,0.18,0.06,1)
		[NoScaleOffset] _RustTexture ("Rust Texture (tiled)", 2D) = "gray" {}
		[NoScaleOffset] [Normal] _RustBumpTexture ("Rust Bump (tiled)", 2D) = "bump" {}
		_RustTiling ("Rust Tiling", Float) = 3
		_RustBumpStrength ("Rust Bump Strength", Range(0, 4)) = 1
		_RustStreakFrequency ("Rust Streak Frequency", Float) = 2
		[HideInInspector] _texcoord ("", 2D) = "white" {}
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