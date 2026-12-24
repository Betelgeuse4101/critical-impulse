using UnityEngine;

namespace CriticalImpulse.Presentation
{
    [CreateAssetMenu(menuName = "Critical Impulse/Opponent")]
    public sealed class OpponentProfile : ScriptableObject
    {
        [SerializeField] private string opponentName;
        [SerializeField] private string genitiveName;
        [SerializeField] private string title;
        [SerializeField, Min(0)] private int measurements;
        [SerializeField, Min(1)] private int criticalCells;
        [SerializeField, Range(0, 100)] private int measurementChance = 20;

        public string Name => opponentName;
        public string GenitiveName => genitiveName;
        public string Title => title;
        public int Measurements => measurements;
        public int CriticalCells => criticalCells;
        public int MeasurementChance => measurementChance;
    }
}
