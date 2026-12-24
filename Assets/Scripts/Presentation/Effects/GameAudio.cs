using UnityEngine;

namespace CriticalImpulse.Presentation
{
    internal sealed class GameAudio
    {
        private readonly AudioSource ambience;
        private readonly AudioSource effects;
        private readonly AudioClip charge = Load("charge");
        private readonly AudioClip arc = Load("arc");
        private readonly AudioClip measure = Load("measure");
        private readonly AudioClip damage = Load("damage");
        private readonly AudioClip victory = Load("victory");
        private readonly AudioClip defeat = Load("defeat");
        private readonly AudioClip module = Load("module");

        public GameAudio(GameObject owner)
        {
            var listener = Camera.main != null
                ? Camera.main.gameObject : owner;
            if (Object.FindAnyObjectByType<AudioListener>() == null)
                listener.AddComponent<AudioListener>();

            ambience = owner.AddComponent<AudioSource>();
            ambience.playOnAwake = false;
            ambience.loop = true;
            ambience.clip = Load("ambience");
            effects = owner.AddComponent<AudioSource>();
            effects.playOnAwake = false;
        }

        public float Volume
        {
            set
            {
                effects.volume = value;
                ambience.volume = value * 0.25f;
            }
        }

        public void StartDuel()
        {
            if (ambience.clip != null && !ambience.isPlaying)
                ambience.Play();
        }

        public void StopDuel()
        {
            ambience.Stop();
            effects.Stop();
        }

        public void Charge() => Play(charge);
        public void Arc(bool critical) => Play(arc, critical ? 1f : 0.55f);
        public void Measurement() => Play(measure);
        public void Damage() => Play(damage);
        public void Module() => Play(module);
        public void Result(bool won) => Play(won ? victory : defeat);

        private void Play(AudioClip clip, float gain = 1f)
        {
            if (clip != null) effects.PlayOneShot(clip, gain);
        }

        private static AudioClip Load(string name)
        {
            var clip = Resources.Load<AudioClip>($"GameSounds/{name}");
            if (clip == null)
                Debug.LogError($"Не найден звук GameSounds/{name}.");
            return clip;
        }
    }
}
