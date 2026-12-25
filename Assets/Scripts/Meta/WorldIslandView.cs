using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    // Layout lives in the prefab. Slot transforms define slide destinations and drop areas.
    public sealed class WorldIslandView : MonoBehaviour
    {
        public RectTransform board;
        public RectTransform[] slots;
        public WorldTileView[] tiles;
        public WorldTileView empty;
        public TMP_Text message, moves, completion, finalHelp, motionLabel;
        public GameObject taskControls, finalTray, completeControls;
        public Button hint, undo, reset, claim, finalTile, celebrate, play, motion;
        public WorldTileInput finalInput;
        public Image rewardTrack, rewardFill;
        public WorldTileAmbient[] ambient;

        public void Place(WorldTileView tile, int position)
        {
            tile.transform.SetParent(slots[position], false);
            tile.RestoreOffset();
        }
    }
}
