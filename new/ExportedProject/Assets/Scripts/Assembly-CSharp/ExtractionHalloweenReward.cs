using System;
using System.Collections.Generic;

public static class ExtractionHalloweenReward
{
	public struct Pumpkin
	{
		public int size;

		public int value;
	}

	public static int BonusRound(double _value)
	{
		if (double.IsNaN(_value) || _value <= 0.0)
		{
			return 0;
		}
		return (int)Math.Min(214748364.0, Math.Max(1.0, Math.Floor(_value / 10.0 + 0.5))) * 10;
	}

	public static void PumpkinsSplit(int _bonus, int _seed, List<Pumpkin> _pumpkins)
	{
		_pumpkins.Clear();
		int num = BonusRound(_bonus) / 10;
		if (num != 0)
		{
			int[] array = PumpkinSizesGet(num * 10);
			int num2 = 0;
			int[] array2 = array;
			foreach (int num3 in array2)
			{
				num2 += 1 << num3;
			}
			int[] array3 = new int[array.Length];
			int[] array4 = new int[array.Length];
			int[] array5 = new int[array.Length];
			int num4 = num;
			for (int j = 0; j < array.Length; j++)
			{
				double num5 = (double)num * (double)(1 << array[j]) / (double)num2;
				array3[j] = (int)Math.Floor(num5);
				array4[j] = Math.Max(1, (int)Math.Ceiling(num5 * 0.8));
				array5[j] = (int)Math.Floor(num5 * 1.2);
				num4 -= array3[j];
			}
			int num6 = array.Length - 1;
			while (num4 > 0)
			{
				array3[num6]++;
				num4--;
				num6--;
			}
			PumpkinValuesRandomize(array3, array4, array5, _seed);
			for (int k = 0; k < array.Length; k++)
			{
				_pumpkins.Add(new Pumpkin
				{
					size = array[k],
					value = array3[k] * 10
				});
			}
		}
	}

	private static void PumpkinValuesRandomize(int[] _values, int[] _minimumValues, int[] _maximumValues, int _seed)
	{
		uint _state = (uint)(_seed | 1);
		for (int i = 0; i < _values.Length * 12; i++)
		{
			int num = RandomValueGet(ref _state, _values.Length);
			int num2 = RandomValueGet(ref _state, _values.Length);
			if (num != num2)
			{
				int num3 = Math.Min(_values[num] - _minimumValues[num], _maximumValues[num2] - _values[num2]);
				if (num3 > 0)
				{
					int num4 = RandomValueGet(ref _state, num3 + 1);
					_values[num] -= num4;
					_values[num2] += num4;
				}
			}
		}
	}

	private static int[] PumpkinSizesGet(int _bonus)
	{
		if (_bonus >= 60000)
		{
			return new int[5] { 2, 2, 2, 2, 2 };
		}
		if (_bonus >= 50000)
		{
			return new int[5] { 1, 2, 2, 2, 2 };
		}
		if (_bonus >= 40000)
		{
			return new int[5] { 1, 1, 2, 2, 2 };
		}
		if (_bonus >= 30000)
		{
			return new int[5] { 0, 1, 1, 2, 2 };
		}
		if (_bonus >= 20000)
		{
			return new int[4] { 0, 1, 1, 2 };
		}
		if (_bonus >= 12000)
		{
			return new int[3] { 0, 1, 2 };
		}
		if (_bonus >= 8000)
		{
			return new int[3] { 0, 1, 1 };
		}
		if (_bonus >= 4000)
		{
			return new int[2] { 0, 1 };
		}
		if (_bonus >= 1500)
		{
			return new int[2];
		}
		return new int[1];
	}

	private static int RandomValueGet(ref uint _state, int _exclusiveMaximum)
	{
		_state ^= _state << 13;
		_state ^= _state >> 17;
		_state ^= _state << 5;
		return (int)(_state % (uint)_exclusiveMaximum);
	}
}
