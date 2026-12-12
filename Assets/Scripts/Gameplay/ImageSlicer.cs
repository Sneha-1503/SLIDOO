using UnityEngine;

namespace Slidoo
{
	public static class ImageSlicer
	{
		public static Rect[] GetUVRects(int gridSize)
		{
			Rect[] array = new Rect[gridSize * gridSize];
			float num = 1f / (float)gridSize;
			for (int i = 0; i < gridSize; i++)
			{
				for (int j = 0; j < gridSize; j++)
				{
					float x = (float)j * num;
					float y = (float)(gridSize - 1 - i) * num;
					array[i * gridSize + j] = new Rect(x, y, num, num);
				}
			}
			return array;
		}
	}
}
