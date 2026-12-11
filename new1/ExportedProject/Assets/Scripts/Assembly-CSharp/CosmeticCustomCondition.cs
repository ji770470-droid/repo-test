using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CosmeticCustomCondition : MonoBehaviour
{
	public enum Type
	{
		Enemy_SlowMouth = 0,
		Player_Crown = 1,
		Player_DeathHead = 2,
		HeadTopMesh_Shape_Big = 3,
		FootRight_Shape_Long = 4,
		FootLeft_Shape_Long = 5,
		FootRight_Shape_Normal = 6,
		FootLeft_Shape_Normal = 7,
		FootRight_Shape_Short = 8,
		FootLeft_Shape_Short = 9,
		BodyTop_Overlap_HeadBottom = 10,
		HeadBottom_Overlap_BodyTop = 11,
		HeadBottom_OverrideFlat = 12,
		BodyTop_OverrideFlat = 13,
		HeadTopMesh_Shape_Default = 14,
		HeadTopMesh_Shape_Tiny = 15,
		EyeRight_Disable = 16,
		EyeLeft_Disable = 17,
		BodyTop_Overlap_BodyBottom_Front = 18,
		BodyTop_Overlap_BodyBottom_Back = 19,
		BodyBottom_ProtrudeFront = 20,
		BodyBottom_Protrude = 21,
		Hat_Shape_Wide = 22,
		BodyTop_State_Flat = 23,
		HeadBottom_State_Flat = 24,
		Player_LookDown_Restrict = 25,
		Eyewear_Shape_VeryTall_Inner = 26,
		Eyewear_Shape_Tall = 27,
		Hat_Overlap_FaceTop = 28,
		Hat_Overlap_FaceBottom = 29,
		Eyewear_Overlap_FaceTop = 30,
		Eyewear_Overlap_FaceBottom = 31,
		FaceBottom_Protrude = 32,
		Eyewear_Overlap_FaceBottom_Protrude = 33,
		FaceTop_Shape_Huge = 34,
		FaceTop_Shape_Tall = 35,
		BodyTopMesh_Shape_Default = 36,
		BodyTopMesh_Shape_Big = 37,
		BodyTopMesh_Shape_Tiny = 38,
		BodyBottomMesh_Shape_Default = 39,
		BodyBottomMesh_Shape_Big = 40,
		BodyBottomMesh_Shape_Tiny = 41,
		ArmRightMesh_Shape_Default = 42,
		ArmRightMesh_Shape_Big = 43,
		ArmRightMesh_Shape_Tiny = 44,
		ArmLeftMesh_Shape_Default = 45,
		ArmLeftMesh_Shape_Big = 46,
		ArmLeftMesh_Shape_Tiny = 47,
		LegRightMesh_Shape_Default = 48,
		LegRightMesh_Shape_Big = 49,
		LegRightMesh_Shape_Tiny = 50,
		LegLeftMesh_Shape_Default = 51,
		LegLeftMesh_Shape_Big = 52,
		LegLeftMesh_Shape_Tiny = 53,
		FootRight_Protrude = 54,
		FootLeft_Protrude = 55,
		HeadTop_Covered_TopMiddle = 56,
		HeadTopMesh_Shape_Unchanged = 57,
		HeadBottomMesh_Shape_Unchanged = 58,
		HeadBottomMesh_Shape_Default = 59,
		HeadBottomMesh_Shape_Big = 60,
		HeadBottomMesh_Shape_Tiny = 61,
		BodyTopMesh_Shape_Unchanged = 62,
		BodyBottomMesh_Shape_Unchanged = 63,
		ArmRightMesh_Shape_Unchanged = 64,
		ArmLeftMesh_Shape_Unchanged = 65,
		LegRightMesh_Shape_Unchanged = 66,
		LegLeftMesh_Shape_Unchanged = 67,
		Ears_Shape_Tall = 68,
		FaceBottom_Overlap_HeadBottom = 69,
		FaceTop_Shape_VeryTall = 70,
		ArmRightMesh_Shape_BigUpper = 71,
		ArmLeftMesh_Shape_BigUpper = 72,
		ArmRightMesh_Shape_BigLower = 73,
		ArmLeftMesh_Shape_BigLower = 74,
		HeadTopMesh_Shape_MissingRight = 75,
		FaceTop_Covered_Middle = 76,
		FaceTop_Covered_Left = 77,
		FaceTop_Covered_Right = 78,
		Eyewear_Shape_EyesRight = 79,
		Eyewear_Shape_EyesLeft = 80,
		Eyewear_Shape_EyesBoth = 81,
		Eyewear_Shape_VeryTall_Outer = 82,
		EyeLidRightMesh_Protrude = 83,
		EyeLidLeftMesh_Protrude = 84,
		FaceTop_Overlap_FaceBottom = 85,
		HeadBottom_Protrude = 86,
		BodyBottomMesh_Shape_Wide = 87,
		BodyBottomMesh_Shape_Tall = 88,
		ArmLeftMesh_Shape_Huge = 89,
		ArmRightMesh_Shape_Huge = 90,
		LegRightMesh_Shape_BigUpper = 91,
		LegRightMesh_Shape_BigLower = 92,
		LegRightMesh_Shape_Huge = 93,
		LegLeftMesh_Shape_BigUpper = 94,
		LegLeftMesh_Shape_BigLower = 95,
		LegLeftMesh_Shape_Huge = 96,
		Hat_Push_Out_Eyebrows_Big = 97,
		Hat_Hide_Right_Eyebrow = 98,
		Hat_Push_Out_Eyebrows_Small = 99
	}

	private Cosmetic cosmetic;

	public List<Type> types;

	internal static IEnumerable<Type> GetTypes()
	{
		return from Type type in Enum.GetValues(typeof(Type))
			orderby type.ToString()
			select type;
	}

	private void Start()
	{
		cosmetic = GetComponentInParent<Cosmetic>();
	}

	private void Update()
	{
		if (!cosmetic.playerCosmetics)
		{
			return;
		}
		foreach (Type type in types)
		{
			cosmetic.playerCosmetics.ConditionCustomSet(type);
		}
	}
}
