using System;
using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    [Serializable]
    internal sealed class FoeSheets
    {
        [SerializeField] private Sprite tagSprite;
        [SerializeField] private Sprite[] batFrames;
        [SerializeField] private Sprite[] chargerFrames;
        [SerializeField] private Sprite[] bomberFrames;
        [SerializeField] private Sprite[] pufferFrames;
        [SerializeField] private Sprite[] phantomFrames;
        [SerializeField] private Sprite[] sniperFrames;
        [SerializeField] private Sprite[] splitterFrames;
        [SerializeField] private Sprite[] hiveFrames;
        [SerializeField] private Sprite[] wispFrames;
        [SerializeField] private Sprite padSprite;
        [SerializeField] private Sprite[] buttonFrames;

        public Sprite TagSprite => tagSprite;
        public Sprite[] BatFrames => batFrames;
        public Sprite[] ChargerFrames => chargerFrames;
        public Sprite[] BomberFrames => bomberFrames;
        public Sprite[] PufferFrames => pufferFrames;
        public Sprite[] PhantomFrames => phantomFrames;
        public Sprite[] SniperFrames => sniperFrames;
        public Sprite[] SplitterFrames => splitterFrames;
        public Sprite[] HiveFrames => hiveFrames;
        public Sprite[] WispFrames => wispFrames;
        public Sprite PadSprite => padSprite;
        public Sprite[] ButtonFrames => buttonFrames;
    }
}
