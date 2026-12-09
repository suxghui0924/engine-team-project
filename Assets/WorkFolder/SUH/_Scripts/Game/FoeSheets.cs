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
        [SerializeField] private Sprite[] relayFrames;
        [SerializeField] private Sprite[] bouncyFrames;
        [SerializeField] private Sprite[] reverseFrames;
        [SerializeField] private Sprite[] slowFrames;
        [SerializeField] private Sprite[] anchorFrames;
        [SerializeField] private Sprite[] miniFrames;
        [SerializeField] private Sprite padSprite;
        [SerializeField] private Sprite[] buttonFrames;
        [SerializeField] private Sprite arrowSprite;
        [SerializeField] private Sprite laserSprite;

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
        public Sprite[] RelayFrames => relayFrames;
        public Sprite[] BouncyFrames => bouncyFrames;
        public Sprite[] ReverseFrames => reverseFrames;
        public Sprite[] SlowFrames => slowFrames;
        public Sprite[] AnchorFrames => anchorFrames;
        public Sprite[] MiniFrames => miniFrames;
        public Sprite PadSprite => padSprite;
        public Sprite[] ButtonFrames => buttonFrames;
        public Sprite ArrowSprite => arrowSprite;
        public Sprite LaserSprite => laserSprite;
    }
}
