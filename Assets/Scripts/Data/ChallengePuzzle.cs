using System;
using System.Collections.Generic;

namespace Slidoo
{
	public class ChallengePuzzle
	{
		public int[] board;

		public int[] solutionTiles;

		public int minimumMoves;

		private static int Distance(int position, int tile, int size)
		{
			return Math.Abs(position / size - tile / size) + Math.Abs(position % size - tile % size);
		}

		public static ChallengePuzzle Generate(int size, int minimum, int maximum, int seed)
		{
			if (size < 3 || size > 6 || minimum < 1 || maximum < minimum)
			{
				throw new ArgumentException("Invalid challenge puzzle range.");
			}
			Random random = new Random(seed);
			int num = random.Next(minimum, maximum + 1);
			for (int i = 0; i < 20000; i++)
			{
				int[] array = new int[size * size];
				for (int j = 0; j < array.Length; j++)
				{
					array[j] = j;
				}
				int num2 = array.Length - 1;
				array[num2] = -1;
				List<int> list = new List<int>();
				for (int k = 0; k < num; k++)
				{
					List<int> list2 = new List<int>(4);
					int[] array2 = new int[4]
					{
						num2 - size,
						num2 + size,
						num2 - 1,
						num2 + 1
					};
					foreach (int num3 in array2)
					{
						if (num3 >= 0 && num3 < array.Length && Distance(num3, num2, size) == 1 && Distance(num2, array[num3], size) > Distance(num3, array[num3], size))
						{
							list2.Add(num3);
						}
					}
					if (list2.Count == 0)
					{
						break;
					}
					int num4 = list2[random.Next(list2.Count)];
					list.Add(array[num4]);
					array[num2] = array[num4];
					array[num4] = -1;
					num2 = num4;
				}
				if (list.Count == num)
				{
					list.Reverse();
					ChallengePuzzle obj = new ChallengePuzzle
					{
						board = array,
						solutionTiles = list.ToArray(),
						minimumMoves = num
					};
					if (!obj.Validate(size))
					{
						throw new InvalidOperationException("Puzzle validation failed.");
					}
					return obj;
				}
			}
			throw new InvalidOperationException("Could not generate a validated puzzle in this range.");
		}

		public bool Validate(int size)
		{
			int[] array = (int[])board.Clone();
			int num = Array.IndexOf(array, -1);
			int num2 = 0;
			for (int i = 0; i < array.Length; i++)
			{
				if (array[i] >= 0)
				{
					num2 += Distance(i, array[i], size);
				}
			}
			if (num2 != minimumMoves || solutionTiles.Length != minimumMoves)
			{
				return false;
			}
			int[] array2 = solutionTiles;
			foreach (int num3 in array2)
			{
				int num4 = Array.IndexOf(array, num3);
				if (num4 < 0 || Distance(num4, num, size) != 1)
				{
					return false;
				}
				array[num] = num3;
				array[num4] = -1;
				num = num4;
			}
			for (int k = 0; k < array.Length - 1; k++)
			{
				if (array[k] != k)
				{
					return false;
				}
			}
			return array[^1] == -1;
		}
	}
}
