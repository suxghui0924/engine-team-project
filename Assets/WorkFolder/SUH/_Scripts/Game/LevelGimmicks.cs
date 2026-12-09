using System.Collections.Generic;
using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    internal sealed class LevelGimmicks
    {
        private sealed class Block
        {
            public SpriteRenderer Render;
            public Vector2 Pos;
            public Vector2 Half;
            public int Phase;
            public string Id;
            public bool Live;
            public bool Waiting;
        }

        private sealed class Trigger
        {
            public SpriteRenderer Render;
            public Vector2 Pos;
            public Vector2 Dir;
            public string Id;
            public int Mate = -1;
            public float ReadyAt;
            public bool Pressed;
            public bool Reverse;
        }

        private const float PadReach = .6f * LevelMap.Tile;
        private const float PortReach = .7f * LevelMap.Tile;
        private const float ButtonReach = .5f * LevelMap.Tile;
        internal const float BallHalf = .2f;
        private static readonly Color Red = new Color32(198, 28, 74, 255);
        internal static readonly Color Blue = new Color32(60, 140, 255, 255);
        private static readonly Color Gold = new Color32(255, 196, 60, 255);
        private static readonly Color Violet = new Color32(155, 92, 255, 255);
        private static readonly Color Orange = new Color32(255, 97, 24, 255);

        private readonly List<Block> _blocks = new();
        private readonly List<Trigger> _pads = new();
        private readonly List<Trigger> _ports = new();
        private readonly List<Trigger> _buttons = new();
        private readonly SpriteRenderer _marker;
        private readonly LevelRunner _level;
        private readonly LevelLight _lights;
        private readonly FoeSheets _sheets;
        private readonly Sprite _block;
        private readonly Sprite _door;
        private readonly Sprite _ring;
        private int _phase;

        public LevelTraps Traps { get; }

        public LevelGimmicks(LevelRunner level, SpriteRenderer marker, FoeSheets sheets, Sprite block, Sprite fake, Sprite door, Sprite ring, LevelLight lights)
        {
            _level = level;
            _lights = lights;
            _marker = marker;
            _sheets = sheets;
            _block = block;
            _door = door;
            _ring = ring;
            Traps = new LevelTraps(this, level, lights, sheets, block, fake, door, marker.sprite);
        }

        public void Place(LevelSpawn spawn)
        {
            Vector2 pos = _level.World(spawn.Pos);
            switch (spawn.Token)
            {
                case "FLIP":
                case "GATE":
                    bool gate = spawn.Token == "GATE";
                    int phase = gate ? -1 : (int)spawn.Number(5);
                    Vector2 size = spawn.Pair(3) * LevelMap.Tile;
                    SpriteRenderer wall = Mark(gate ? _door : _block, pos, gate ? Gold : phase == 0 ? Red : Blue);
                    wall.drawMode = SpriteDrawMode.Tiled;
                    wall.size = size;
                    _lights.Cast(wall);
                    Block block = new() { Pos = pos, Half = size * .5f, Phase = phase, Id = spawn.Id, Render = wall };
                    _blocks.Add(block);
                    SetBlock(block, gate || phase == _phase);
                    break;

                case "PAD":
                case "RP":
                    bool reverse = spawn.Token == "RP";
                    SpriteRenderer pad = Mark(_sheets.PadSprite, pos, reverse ? Orange : Color.white);
                    pad.transform.localScale = new Vector3(LevelMap.Tile / pad.sprite.bounds.size.x, LevelMap.Tile / pad.sprite.bounds.size.y, 1f);
                    pad.transform.rotation = Quaternion.Euler(0f, 0f, reverse ? 0f : spawn.Number(3));
                    _pads.Add(new Trigger { Pos = pos, Render = pad, Dir = pad.transform.right, Reverse = reverse });
                    break;

                case "PORT":
                    Trigger port = new() { Pos = pos, Render = Mark(_ring, pos, Violet), Id = spawn.Id };
                    int mate = _ports.FindIndex(other => other.Id == port.Id && other.Mate < 0);
                    if (mate >= 0)
                    {
                        port.Mate = mate;
                        _ports[mate].Mate = _ports.Count;
                    }
                    _ports.Add(port);
                    break;

                case "BTN":
                    _buttons.Add(new Trigger { Pos = pos, Render = Mark(_sheets.ButtonFrames[0], pos, Color.white), Id = spawn.Id });
                    break;
                default:
                    Traps.Place(spawn);
                    break;
            }
        }

        public bool Blocked(Vector2 pos, float radius, Vector2 heading = default, Vector2 from = default)
        {
            foreach (Block block in _blocks)
            {
                if (block.Live && LevelGround.Touches(pos, radius, block.Pos, block.Half))
                    return true;
            }
            return Traps.Blocked(pos, radius, heading, from);
        }

        public void Flip(Vector2 pos)
        {
            _phase ^= 1;
            foreach (Block block in _blocks)
            {
                if (block.Phase >= 0)
                    SetPhase(block, pos, _level.WallReach);
            }
            _level.Ground.Changed();
        }

        public void ReleaseBlocks(Vector2 pos)
        {
            float radius = _level.WallReach;
            foreach (Block block in _blocks)
            {
                if (!block.Waiting || LevelGround.Touches(pos, radius, block.Pos, block.Half))
                    continue;

                block.Waiting = false;
                SetBlock(block, true);
                _level.Ground.Changed();
            }
        }

        public bool MoveBall(PlayerBall ball, ref Vector2 pos)
        {
            ReleaseBlocks(pos);
            if (Warp(ref pos))
                _level.Bodies.WarpRider(pos);

            if (ball.Transferring)
                return false;

            foreach (Trigger pad in _pads)
            {
                if (Time.time < pad.ReadyAt || (pad.Pos - pos).sqrMagnitude > PadReach * PadReach)
                    continue;

                pad.ReadyAt = Time.time + .3f;
                ball.transform.position = pos;
                ball.PadDash(pad.Reverse ? -ball.Heading : pad.Dir);
                return true;
            }
            return false;
        }

        public bool Warp(ref Vector2 pos)
        {
            foreach (Trigger port in _ports)
            {
                if (port.Mate < 0 || Time.time < port.ReadyAt || (port.Pos - pos).sqrMagnitude > PortReach * PortReach)
                    continue;

                Trigger mate = _ports[port.Mate];
                port.ReadyAt = mate.ReadyAt = Time.time + .4f;
                pos = mate.Pos;
                return true;
            }
            return false;
        }

        public void Press(Vector2 pos, float radius)
        {
            float reach = ButtonReach + radius;
            foreach (Trigger button in _buttons)
            {
                if (button.Pressed || (pos - button.Pos).sqrMagnitude > reach * reach)
                    continue;

                button.Pressed = true;
                button.Render.sprite = _sheets.ButtonFrames[1];
                foreach (Block gate in _blocks)
                {
                    if (gate.Phase < 0 && gate.Id == button.Id)
                        SetBlock(gate, false);
                }
                _level.Ground.Changed();
            }
        }

        public void Step(float delta, Vector2 pos, float radius)
        {
            Traps.Step(delta, pos, radius);
            foreach (Trigger port in _ports)
            {
                port.Render.transform.Rotate(0f, 0f, 90f * delta);
                port.Render.transform.localScale = Vector3.one * (1f + .1f * Mathf.Sin(Time.time * 5f));
            }
        }

        public void Reset(Vector2 pos)
        {
            Traps.Reset(pos, BallHalf);
            _phase = 0;
            foreach (Block block in _blocks)
            {
                if (block.Phase < 0)
                    SetBlock(block, true);
                else
                    SetPhase(block, pos, BallHalf);
            }
            foreach (Trigger pad in _pads)
                pad.ReadyAt = 0f;
            foreach (Trigger port in _ports)
                port.ReadyAt = 0f;
            foreach (Trigger button in _buttons)
            {
                button.Pressed = false;
                button.Render.sprite = _sheets.ButtonFrames[0];
            }
            _level.Ground.Changed();
        }

        public void Clear()
        {
            Traps.Clear();
            foreach (Block block in _blocks)
                Object.Destroy(block.Render.gameObject);
            foreach (Trigger pad in _pads)
                Object.Destroy(pad.Render.gameObject);
            foreach (Trigger port in _ports)
                Object.Destroy(port.Render.gameObject);
            foreach (Trigger button in _buttons)
                Object.Destroy(button.Render.gameObject);

            _pads.Clear();
            _ports.Clear();
            _buttons.Clear();
            _blocks.Clear();
            _phase = 0;
        }

        internal SpriteRenderer Mark(Sprite sprite, Vector2 pos, Color tint)
        {
            SpriteRenderer mark = Object.Instantiate(_marker, _level.transform);
            mark.sprite = sprite;
            mark.color = tint;
            mark.sortingOrder = _marker.sortingOrder + 1;
            mark.transform.position = pos;
            mark.transform.localScale = Vector3.one;
            mark.gameObject.SetActive(true);
            return mark;
        }

        private void SetPhase(Block block, Vector2 pos, float radius)
        {
            block.Waiting = block.Phase == _phase && LevelGround.Touches(pos, radius, block.Pos, block.Half);
            SetBlock(block, block.Phase == _phase && !block.Waiting);
        }

        private void SetBlock(Block block, bool solid)
        {
            block.Live = solid;
            _lights.Cast(block.Render, solid);
            if (block.Phase < 0)
            {
                block.Render.gameObject.SetActive(solid);
                return;
            }
            Color tint = block.Phase == 0 ? Red : Blue;
            tint.a = solid ? 1f : .22f;
            block.Render.color = tint;
        }
    }
}
