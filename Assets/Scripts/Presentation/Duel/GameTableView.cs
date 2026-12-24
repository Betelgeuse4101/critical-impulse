using System.Collections.Generic;
using CriticalImpulse.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace CriticalImpulse.Presentation
{
    public sealed class GameTableView : MonoBehaviour
    {
        [SerializeField] private Text eventLogText;
        [SerializeField] private Image generatorIndicator;
        [SerializeField] private Image[] queueCells;
        [SerializeField] private Image[] playerSegments;
        [SerializeField] private Image[] opponentSegments;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button menuButton;
        [SerializeField] private RectTransform generatorOrigin;
        [SerializeField] private RectTransform playerTarget;
        [SerializeField] private RectTransform opponentTarget;
        [SerializeField] private ImpulsePhysicsView physicsView;
        [SerializeField] private GameObject keyboardHints;

        private readonly Dictionary<Participant,
            (RectTransform Target, Image[] Segments, Color Tint)> stabilizers =
            new Dictionary<Participant,
                (RectTransform Target, Image[] Segments, Color Tint)>();

        private RectTransform chargeMeter;
        private RectTransform needle;
        private Text cellSymbol;
        private Text voltLine;
        private Transform voltFace;
        private float reactionTime;
        private Image playerToken;
        private Image opponentToken;
        private int lastPlayerTokens = -1;
        private int lastOpponentTokens = -1;
        private float playerTokenPulse;
        private float opponentTokenPulse;
        private int visibleCells;

        public Button RestartButton => restartButton;
        public Button MenuButton => menuButton;
        public RectTransform GeneratorOrigin => generatorOrigin;
        public ImpulsePhysicsView PhysicsView => physicsView;
        public int SegmentCount => playerSegments.Length;
        public int CellCount => queueCells.Length;

        public void ConfigureArt()
        {
            var generator = transform.Find("ElectroSynth");
            chargeMeter = (RectTransform)generator.Find("ChargeFill");
            var icon = UiWidgets.Image(generator, "GeneratorTexture",
                20, 173, 36, 36, UiStyle.Muted);
            icon.sprite = UiWidgets.LoadSprite("generator");
            icon.preserveAspect = true;

            var arm = UiWidgets.Image(generator, "VoltageNeedle",
                283, 193, 26, 2, UiStyle.Player);
            needle = arm.rectTransform;
            needle.pivot = new Vector2(0f, 0.5f);
            cellSymbol = UiWidgets.Label(generator, eventLogText.font,
                "CellSymbol", "?", 178, 107, 64, 64, 34);

            var token = UiWidgets.LoadSprite("token");
            playerToken = UiWidgets.Image(transform, "PlayerTokenIcon",
                105, 513, 25, 25, UiStyle.Player);
            opponentToken = UiWidgets.Image(transform, "VoltTokenIcon",
                1223, 513, 25, 25, UiStyle.Opponent);
            playerToken.sprite = opponentToken.sprite = token;

            var segment = UiWidgets.LoadSprite("stabilizer");
            ApplySprite(playerSegments, segment);
            ApplySprite(opponentSegments, segment);
            ApplySprite(queueCells, UiWidgets.LoadSprite("cell"));
            voltLine = UiWidgets.Label(transform, eventLogText.font,
                "VoltLine", string.Empty, 420, 540, 760, 27, 16);
            voltLine.color = UiStyle.Opponent;
            voltLine.fontStyle = FontStyle.Italic;
            voltFace = transform.Find("ProfessorPortrait");
            SetCharge(0f);
        }

        public void SetKeyboardHintsVisible(bool visible) =>
            keyboardHints.SetActive(visible);

        public void SetEventLog(string message) => eventLogText.text = message;

        public void SetGeneratorIndicator(Color tint, string symbol = "?")
        {
            generatorIndicator.color = tint;
            cellSymbol.text = symbol;
            cellSymbol.color = UiStyle.Background;
        }

        public void SetCharge(float voltage)
        {
            voltage = Mathf.Clamp01(voltage);
            chargeMeter.localScale = new Vector3(voltage, 1f, 1f);
            needle.localRotation = Quaternion.Euler(0, 0,
                Mathf.Lerp(-55f, 55f, voltage));
            if (visibleCells > 0)
                queueCells[0].rectTransform.localScale =
                    Vector3.one * (1f + 0.22f * voltage);
        }

        public void SetVoltLine(string line, bool react)
        {
            voltLine.text = line;
            if (!react) return;
            reactionTime = 0.40f;
        }

        public void BindParticipants(Participant player, Participant opponent)
        {
            stabilizers.Clear();
            stabilizers.Add(player, (playerTarget, playerSegments, UiStyle.Player));
            stabilizers.Add(opponent,
                (opponentTarget, opponentSegments, UiStyle.Opponent));
        }

        public RectTransform Destination(Participant target) =>
            stabilizers[target].Target;

        public Color ParticipantColor(Participant participant) =>
            stabilizers[participant].Tint;

        public void SetSegments(Participant participant)
        {
            var stabilizer = stabilizers[participant];
            PaintSegments(stabilizer.Segments, participant.Segments,
                stabilizer.Tint);
        }

        public void SetQueue(int cells)
        {
            visibleCells = cells;
            for (int i = 0; i < queueCells.Length; i++)
            {
                queueCells[i].gameObject.SetActive(i < cells);
                queueCells[i].color = UiStyle.Muted;
                queueCells[i].rectTransform.localScale = Vector3.one;
            }
        }

        public void SetTokens(int player, int opponent)
        {
            if (lastPlayerTokens >= 0 && lastPlayerTokens != player)
                playerTokenPulse = 0.40f;
            if (lastOpponentTokens >= 0 && lastOpponentTokens != opponent)
                opponentTokenPulse = 0.40f;
            lastPlayerTokens = player;
            lastOpponentTokens = opponent;
        }

        public void FlashDamage(Participant target, int amount)
        {
            var segments = stabilizers[target].Segments;
            int remaining = target.Segments;
            int last = Mathf.Min(segments.Length, remaining + amount);
            for (int i = remaining; i < last; i++)
            {
                segments[i].color = UiStyle.Text;
                segments[i].rectTransform.localScale = Vector3.one * 1.12f;
            }
        }

        private void Update()
        {
            if (voltFace == null) return;
            Pulse(voltFace, ref reactionTime, 0.08f);
            Pulse(playerToken.rectTransform, ref playerTokenPulse, 0.22f);
            Pulse(opponentToken.rectTransform, ref opponentTokenPulse, 0.22f);
        }

        private static void Pulse(Transform target, ref float time, float size)
        {
            if (time <= 0f) return;
            time = Mathf.Max(0f, time - Time.unscaledDeltaTime);
            target.localScale = Vector3.one *
                (1f + size * Mathf.Sin(time * 8f));
        }

        private void OnDisable()
        {
            if (voltFace != null) voltFace.localScale = Vector3.one;
            reactionTime = playerTokenPulse = opponentTokenPulse = 0f;
            lastPlayerTokens = lastOpponentTokens = -1;
            if (playerToken != null)
                playerToken.rectTransform.localScale = Vector3.one;
            if (opponentToken != null)
                opponentToken.rectTransform.localScale = Vector3.one;
            if (chargeMeter != null) SetCharge(0f);
        }

        private static void ApplySprite(Image[] images, Sprite sprite)
        {
            if (sprite == null) return;
            foreach (var image in images)
            {
                image.sprite = sprite;
                image.type = Image.Type.Simple;
                image.preserveAspect = true;
            }
        }

        private static void PaintSegments(
            Image[] segments, int remaining, Color color)
        {
            for (int i = 0; i < segments.Length; i++)
            {
                segments[i].rectTransform.localScale = Vector3.one;
                segments[i].color = i < remaining ? color : UiStyle.Button;
            }
        }
    }
}
