using System.Collections.Generic;
using UnityEngine;

namespace Slidoo
{
	public class ShuffleBag : MonoBehaviour
	{
		private readonly List<int> _bag = new List<int>();

		private int _cursor;

		public static ShuffleBag Instance { get; private set; }

		private void Awake()
		{
			if (Instance != null)
			{
				Object.Destroy(base.gameObject);
				return;
			}
			Instance = this;
			Refill();
		}

		public Texture2D NextImage()
		{
			int num = NextIndex();
			string text = $"Puzzles/puzzle_{num + 1:D2}";
			Texture2D texture2D = Resources.Load<Texture2D>(text);
			if (texture2D == null)
			{
				Debug.LogWarning("[ShuffleBag] Missing image at Resources/" + text);
			}
			return texture2D;
		}

		private int NextIndex()
		{
			if (_cursor >= _bag.Count)
			{
				Refill();
			}
			return _bag[_cursor++];
		}

		private void Refill()
		{
			_bag.Clear();
			for (int i = 0; i < 30; i++)
			{
				_bag.Add(i);
			}
			for (int num = _bag.Count - 1; num > 0; num--)
			{
				int num2 = Random.Range(0, num + 1);
				List<int> bag = _bag;
				int index = num;
				List<int> bag2 = _bag;
				int index2 = num2;
				int num3 = _bag[num2];
				int num4 = _bag[num];
				int num5 = (bag[index] = num3);
				num5 = (bag2[index2] = num4);
			}
			_cursor = 0;
		}
	}
}
