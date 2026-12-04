using System.Collections.Generic;
using UnityEngine;
using MoonpetalValley.Core;

namespace MoonpetalValley.Audio
{
    public class AudioManager : MonoBehaviour
    {
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip bgmCozyClip;
        [SerializeField] private AudioClip sfxUiClick;
        [SerializeField] private AudioClip sfxTool;
        [SerializeField] private AudioClip sfxSlash;
        [SerializeField] private AudioClip sfxHit;
        [SerializeField] private AudioClip sfxPickup;
        [SerializeField] private AudioClip sfxBloom;

        public bool IsMuted { get; private set; }

        private int _lastStamina = 100;
        private readonly Dictionary<string, AudioClip> _voiceBlips = new Dictionary<string, AudioClip>();
        private float _lastBlipTime;
        private float _bgmBaseVolume = 0.25f;
        private float _sfxVolumeScale = 1f;
        private float _suppressStaminaSlashUntil;
        private AudioClip _sfxHealClip;
        private AudioClip _sfxBuffClip;
        private AudioClip _sfxPlayerHurtClip;
        private AudioClip _sfxLowHpBeatClip;
        private AudioClip _sfxEnemyHitCrispClip;
        private AudioClip _sfxCh4ForgeSilver;
        private AudioClip _sfxCh4MistRootDeflect;
        private AudioClip _sfxCh4MistRootCut;
        private AudioClip _sfxCh4MirrorRotate;
        private AudioClip _sfxCh4MirrorChimeOpen;
        private AudioClip _sfxCh4HollowEchoWhisper;
        private AudioClip _sfxCh4MistWardenAwaken;

        private void Awake()
        {
            BuildCharacterVoiceBlips();
            BuildCombatFeedbackClips();
            BuildCh4ProceduralSfxClips();
        }

        private void OnEnable()
        {
            GameEventBus.OnItemChanged += HandleItemChanged;
            GameEventBus.OnEnemyDefeated += HandleEnemyDefeated;
            GameEventBus.OnStoryFlagChanged += HandleStoryFlagChanged;
            GameEventBus.OnStaminaChanged += HandleStaminaChanged;
        }

        private void OnDisable()
        {
            GameEventBus.OnItemChanged -= HandleItemChanged;
            GameEventBus.OnEnemyDefeated -= HandleEnemyDefeated;
            GameEventBus.OnStoryFlagChanged -= HandleStoryFlagChanged;
            GameEventBus.OnStaminaChanged -= HandleStaminaChanged;
        }

        private void Start()
        {
            // [MV-AUDIO-BEGIN]
            if (MusicManager.IsSystemEnabled()) { GameSettingsManager.ApplyAudioAndFlags(); return; }
            // [MV-AUDIO-END]
            if (bgmSource != null && bgmCozyClip != null)
            {
                bgmSource.clip = bgmCozyClip;
                bgmSource.loop = true;
                bgmSource.volume = _bgmBaseVolume;
                bgmSource.Play();
            }
            GameSettingsManager.ApplyAudioAndFlags();
        }

        private void BuildCharacterVoiceBlips()
        {
            _voiceBlips["wen"]  = CreateSoftBlipClip("blip_wen",  520f, 0.045f);
            _voiceBlips["lumi"] = CreateSoftBlipClip("blip_lumi", 790f, 0.042f);
            _voiceBlips["bach"] = CreateSoftBlipClip("blip_bach", 215f, 0.055f);
            _voiceBlips["hana"] = CreateSoftBlipClip("blip_hana", 440f, 0.048f);
            _voiceBlips["toby"] = CreateSoftBlipClip("blip_toby", 630f, 0.040f);
            _voiceBlips["otis"] = CreateSoftBlipClip("blip_otis", 295f, 0.050f);
            _voiceBlips["kael"] = CreateSoftBlipClip("blip_kael", 190f, 0.058f);
            _voiceBlips["mara"] = CreateSoftBlipClip("blip_mara", 365f, 0.046f);
            _voiceBlips["linh"] = CreateSoftBlipClip("blip_linh", 560f, 0.044f); // Step50
            _voiceBlips["evelyn_young"]  = CreateSoftBlipClip("blip_evelyn_young",  500f, 0.046f);
            _voiceBlips["grandma_young"] = _voiceBlips["evelyn_young"];
            _voiceBlips["bach_young"]    = CreateSoftBlipClip("blip_bach_young",    255f, 0.052f);
        }

        private static AudioClip CreateSoftBlipClip(string clipName, float freqHz, float durationSec)
        {
            int sampleRate = 22050;
            int samples = Mathf.Max(256, Mathf.RoundToInt(sampleRate * durationSec));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float norm = (float)i / samples;
                float env = Mathf.Sin(norm * Mathf.PI);
                float tone = Mathf.Sin(2f * Mathf.PI * freqHz * t) * 0.7f
                           + Mathf.Sin(2f * Mathf.PI * (freqHz * 1.5f) * t) * 0.2f;
                data[i] = tone * env * 0.35f;
            }
            AudioClip clip = AudioClip.Create(clipName, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void PlayVoiceBlip(string speakerId)
        {
            if (IsMuted || sfxSource == null) return;
            if (Time.unscaledTime - _lastBlipTime < 0.055f) return;
            _lastBlipTime = Time.unscaledTime;

            string key = string.IsNullOrEmpty(speakerId) ? "wen" : speakerId.ToLowerInvariant();
            if (!_voiceBlips.TryGetValue(key, out AudioClip clip))
                clip = _voiceBlips.TryGetValue("wen", out AudioClip fb) ? fb : null;
            if (clip == null) return;

            float prevPitch = sfxSource.pitch;
            sfxSource.pitch = Random.Range(0.94f, 1.07f);
            sfxSource.PlayOneShot(clip, 0.24f);
            sfxSource.pitch = prevPitch;
        }

        public void ToggleMute()
        {
            SetMuted(!IsMuted);
        }

        public void SetBgmVolume(float normalizedVolume)
        {
            _bgmBaseVolume = Mathf.Clamp01(normalizedVolume) * 0.40f;
            if (bgmSource != null) bgmSource.volume = _bgmBaseVolume;
        }

        public void SetSfxVolume(float normalizedVolume)
        {
            _sfxVolumeScale = Mathf.Clamp01(normalizedVolume);
            if (sfxSource != null) sfxSource.volume = _sfxVolumeScale;
        }

        public void SetMuted(bool muted)
        {
            IsMuted = muted;
            if (bgmSource != null) bgmSource.mute = IsMuted;
            if (sfxSource != null) sfxSource.mute = IsMuted;
        }

        public void PlaySFX(AudioClip clip, float volume = 0.55f)
        {
            if (IsMuted || sfxSource == null || clip == null) return;
            sfxSource.PlayOneShot(clip, volume);
        }

        public void PlayComboSlashSFX(int comboStep, bool isDashStrike)
        {
            // Chặn HandleStaminaChanged phát trùng hoặc phát nhầm tiếng cuốc đất (sfxTool) khi đòn 3 tốn 3 Stamina
            _suppressStaminaSlashUntil = Time.unscaledTime + 0.09f;
            if (IsMuted || sfxSource == null || sfxSlash == null) return;

            float pitch;
            float vol;
            if (isDashStrike)
            {
                pitch = 1.22f;
                vol = 0.50f;
            }
            else if (comboStep == 2)
            {
                pitch = 1.12f;
                vol = 0.48f;
            }
            else if (comboStep == 3)
            {
                pitch = 1.30f;
                vol = 0.62f;
            }
            else
            {
                pitch = 0.96f;
                vol = 0.42f;
            }

            float prevPitch = sfxSource.pitch;
            sfxSource.pitch = pitch;
            sfxSource.PlayOneShot(sfxSlash, vol);
            if (comboStep == 3 && sfxBloom != null)
            {
                sfxSource.pitch = 1.18f;
                sfxSource.PlayOneShot(sfxBloom, 0.24f);
            }
            sfxSource.pitch = prevPitch;
        }

        public void PlayUIClick() => PlaySFX(sfxUiClick, 0.45f);

        private void BuildCombatFeedbackClips()
        {
            _sfxHealClip = CreateChimeArpeggioClip("sfx_heal_proc", new float[] { 523.25f, 659.25f, 783.99f }, 0.34f);
            _sfxBuffClip = CreateBuffWhooshClip("sfx_buff_proc", 0.38f);
            _sfxPlayerHurtClip = CreatePlayerHurtClip("sfx_player_hurt_proc", 0.22f);
            _sfxLowHpBeatClip = CreateHeartbeatClip("sfx_low_hp_beat_proc", 0.16f);
            _sfxEnemyHitCrispClip = CreateEnemyHitCrispClip("sfx_enemy_hit_crisp_proc", 0.10f);
        }

        private static AudioClip CreateChimeArpeggioClip(string clipName, float[] freqs, float durationSec)
        {
            int sr = 22050;
            int samples = Mathf.Max(512, Mathf.RoundToInt(sr * durationSec));
            float[] data = new float[samples];
            int seg = samples / Mathf.Max(1, freqs.Length);
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                int idx = Mathf.Min(freqs.Length - 1, i / Mathf.Max(1, seg));
                float localNorm = (float)(i - idx * seg) / Mathf.Max(1, seg);
                float env = Mathf.Sin(Mathf.Clamp01(localNorm) * Mathf.PI) * (1f - (float)i / samples * 0.35f);
                float f = freqs[idx];
                float sig = Mathf.Sin(2f * Mathf.PI * f * t) * 0.65f + Mathf.Sin(2f * Mathf.PI * f * 2f * t) * 0.22f;
                data[i] = sig * env * 0.42f;
            }
            AudioClip clip = AudioClip.Create(clipName, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateBuffWhooshClip(string clipName, float durationSec)
        {
            int sr = 22050;
            int samples = Mathf.Max(512, Mathf.RoundToInt(sr * durationSec));
            float[] data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float norm = (float)i / samples;
                float freq = Mathf.Lerp(260f, 680f, norm * norm);
                phase += 2f * Mathf.PI * freq / sr;
                float env = Mathf.Sin(norm * Mathf.PI) * Mathf.Pow(1f - norm * 0.4f, 1.2f);
                float tone = Mathf.Sin(phase) * 0.55f + Mathf.Sin(phase * 1.5f) * 0.25f;
                data[i] = tone * env * 0.45f;
            }
            AudioClip clip = AudioClip.Create(clipName, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreatePlayerHurtClip(string clipName, float durationSec)
        {
            int sr = 22050;
            int samples = Mathf.Max(512, Mathf.RoundToInt(sr * durationSec));
            float[] data = new float[samples];
            float phase = 0f;
            uint rng = 2463534242u;
            for (int i = 0; i < samples; i++)
            {
                float norm = (float)i / samples;
                float freq = Mathf.Lerp(175f, 64f, norm);
                phase += 2f * Mathf.PI * freq / sr;
                rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
                float noise = ((rng & 0xFFFF) / 32768f - 1f) * Mathf.Clamp01(1f - norm * 4.5f) * 0.35f;
                float env = Mathf.Pow(1f - norm, 1.7f);
                data[i] = (Mathf.Sin(phase) * 0.78f + noise) * env * 0.62f;
            }
            AudioClip clip = AudioClip.Create(clipName, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateHeartbeatClip(string clipName, float durationSec)
        {
            int sr = 22050;
            int samples = Mathf.Max(512, Mathf.RoundToInt(sr * durationSec));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float norm = (float)i / samples;
                float env = Mathf.Sin(norm * Mathf.PI) * (1f - norm * 0.5f);
                data[i] = Mathf.Sin(2f * Mathf.PI * 58f * t) * env * 0.48f;
            }
            AudioClip clip = AudioClip.Create(clipName, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateEnemyHitCrispClip(string clipName, float durationSec)
        {
            int sr = 22050;
            int samples = Mathf.Max(256, Mathf.RoundToInt(sr * durationSec));
            float[] data = new float[samples];
            float phase = 0f;
            uint rng = 135792468u;
            for (int i = 0; i < samples; i++)
            {
                float norm = (float)i / samples;
                float freq = Mathf.Lerp(340f, 130f, norm);
                phase += 2f * Mathf.PI * freq / sr;
                rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
                float snap = ((rng & 0xFFFF) / 32768f - 1f) * Mathf.Clamp01(1f - norm * 6f) * 0.42f;
                float env = Mathf.Pow(1f - norm, 2.0f);
                data[i] = (Mathf.Sin(phase) * 0.58f + snap) * env * 0.50f;
            }
            AudioClip clip = AudioClip.Create(clipName, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void PlayHealSfx() => PlaySFX(_sfxHealClip != null ? _sfxHealClip : sfxBloom, 0.58f);
        public void PlayBuffSfx() => PlaySFX(_sfxBuffClip != null ? _sfxBuffClip : sfxBloom, 0.62f);
        public void PlayPlayerHurtSfx() => PlaySFX(_sfxPlayerHurtClip != null ? _sfxPlayerHurtClip : sfxHit, 0.72f);
        public void PlayLowHpHeartbeatSfx() => PlaySFX(_sfxLowHpBeatClip, 0.24f);

        private void BuildCh4ProceduralSfxClips()
        {
            _sfxCh4ForgeSilver = CreateAnvilChimeClip("sfx_ch4_forge_silver_proc", 0.55f);
            _sfxCh4MistRootDeflect = CreateDullDeflectClip("sfx_ch4_root_deflect_proc", 0.16f);
            _sfxCh4MistRootCut = CreateMagicSeverClip("sfx_ch4_root_cut_proc", 0.28f);
            _sfxCh4MirrorRotate = CreateStoneRotateClip("sfx_ch4_mirror_rotate_proc", 0.26f);
            _sfxCh4MirrorChimeOpen = CreateChimeArpeggioClip("sfx_ch4_mirror_open_proc", new float[] { 440f, 554.37f, 659.25f, 880f }, 0.72f);
            _sfxCh4HollowEchoWhisper = CreateSpectralWhisperClip("sfx_ch4_echo_whisper_proc", 0.42f);
            _sfxCh4MistWardenAwaken = CreateDeepRumbleChimeClip("sfx_ch4_warden_awaken_proc", 0.95f);
        }

        private static AudioClip CreateAnvilChimeClip(string clipName, float durationSec)
        {
            int sr = 22050;
            int samples = Mathf.Max(512, Mathf.RoundToInt(sr * durationSec));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float norm = (float)i / samples;
                float env = Mathf.Pow(1f - norm, 2.2f);
                float sig = Mathf.Sin(2f * Mathf.PI * 1046.5f * t) * 0.45f
                          + Mathf.Sin(2f * Mathf.PI * 1567.98f * t) * 0.30f
                          + Mathf.Sin(2f * Mathf.PI * 2637.02f * t) * 0.20f * Mathf.Pow(1f - norm, 3.5f);
                data[i] = sig * env * 0.55f;
            }
            AudioClip clip = AudioClip.Create(clipName, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateDullDeflectClip(string clipName, float durationSec)
        {
            int sr = 22050;
            int samples = Mathf.Max(256, Mathf.RoundToInt(sr * durationSec));
            float[] data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float norm = (float)i / samples;
                float freq = Mathf.Lerp(290f, 115f, norm);
                phase += 2f * Mathf.PI * freq / sr;
                float env = Mathf.Pow(1f - norm, 2.4f);
                data[i] = (Mathf.Sin(phase) * 0.7f + Mathf.Sin(phase * 2.7f) * 0.22f) * env * 0.52f;
            }
            AudioClip clip = AudioClip.Create(clipName, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateMagicSeverClip(string clipName, float durationSec)
        {
            int sr = 22050;
            int samples = Mathf.Max(512, Mathf.RoundToInt(sr * durationSec));
            float[] data = new float[samples];
            float phase = 0f;
            uint rng = 987654321u;
            for (int i = 0; i < samples; i++)
            {
                float norm = (float)i / samples;
                float freq = Mathf.Lerp(920f, 240f, norm);
                phase += 2f * Mathf.PI * freq / sr;
                rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
                float snap = ((rng & 0xFFFF) / 32768f - 1f) * Mathf.Clamp01(1f - norm * 3.5f) * 0.35f;
                float env = Mathf.Sin(Mathf.Clamp01(norm * 5f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - norm, 1.8f);
                data[i] = (Mathf.Sin(phase) * 0.55f + snap) * env * 0.56f;
            }
            AudioClip clip = AudioClip.Create(clipName, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateStoneRotateClip(string clipName, float durationSec)
        {
            int sr = 22050;
            int samples = Mathf.Max(512, Mathf.RoundToInt(sr * durationSec));
            float[] data = new float[samples];
            uint rng = 192837465u;
            float lp = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float norm = (float)i / samples;
                rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
                float raw = (rng & 0xFFFF) / 32768f - 1f;
                lp = Mathf.Lerp(lp, raw, 0.14f);
                float ping = Mathf.Sin(2f * Mathf.PI * 660f * t) * Mathf.Clamp01((norm - 0.55f) * 3f) * (1f - norm) * 0.45f;
                float grindEnv = Mathf.Sin(norm * Mathf.PI) * 0.55f;
                data[i] = (lp * grindEnv + ping) * 0.58f;
            }
            AudioClip clip = AudioClip.Create(clipName, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateSpectralWhisperClip(string clipName, float durationSec)
        {
            int sr = 22050;
            int samples = Mathf.Max(512, Mathf.RoundToInt(sr * durationSec));
            float[] data = new float[samples];
            uint rng = 556677889u;
            float lp = 0f;
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float norm = (float)i / samples;
                float freq = Mathf.Lerp(420f, 210f, norm);
                phase += 2f * Mathf.PI * freq / sr;
                rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
                float raw = (rng & 0xFFFF) / 32768f - 1f;
                lp = Mathf.Lerp(lp, raw, 0.22f);
                float env = Mathf.Sin(norm * Mathf.PI) * (1f - norm * 0.35f);
                data[i] = (lp * 0.45f + Mathf.Sin(phase) * 0.35f) * env * 0.46f;
            }
            AudioClip clip = AudioClip.Create(clipName, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateDeepRumbleChimeClip(string clipName, float durationSec)
        {
            int sr = 22050;
            int samples = Mathf.Max(512, Mathf.RoundToInt(sr * durationSec));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float norm = (float)i / samples;
                float env = Mathf.Sin(Mathf.Clamp01(norm * 3f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - norm, 1.3f);
                float sub = Mathf.Sin(2f * Mathf.PI * 52f * t) * 0.55f + Mathf.Sin(2f * Mathf.PI * 78f * t) * 0.28f;
                float bell = Mathf.Sin(2f * Mathf.PI * 392f * t) * 0.18f * Mathf.Pow(1f - norm, 2.2f);
                data[i] = (sub + bell) * env * 0.62f;
            }
            AudioClip clip = AudioClip.Create(clipName, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void PlayCh4ForgeSilverSfx() => PlaySFX(_sfxCh4ForgeSilver != null ? _sfxCh4ForgeSilver : sfxBloom, 0.68f);
        public void PlayCh4MistRootDeflectSfx() => PlaySFX(_sfxCh4MistRootDeflect != null ? _sfxCh4MistRootDeflect : sfxTool, 0.58f);
        public void PlayCh4MistRootCutSfx() => PlaySFX(_sfxCh4MistRootCut != null ? _sfxCh4MistRootCut : sfxSlash, 0.64f);
        public void PlayCh4MirrorRotateSfx() => PlaySFX(_sfxCh4MirrorRotate != null ? _sfxCh4MirrorRotate : sfxUiClick, 0.60f);
        public void PlayCh4MirrorChimeOpenSfx() => PlaySFX(_sfxCh4MirrorChimeOpen != null ? _sfxCh4MirrorChimeOpen : sfxBloom, 0.72f);
        public void PlayCh4HollowEchoWhisperSfx() => PlaySFX(_sfxCh4HollowEchoWhisper != null ? _sfxCh4HollowEchoWhisper : sfxHit, 0.50f);
        public void PlayCh4MistWardenAwakenSfx() => PlaySFX(_sfxCh4MistWardenAwaken != null ? _sfxCh4MistWardenAwaken : sfxHit, 0.72f);

        public void PlayEnemyHitCrispSfx(bool heavy = false)
        {
            if (IsMuted || sfxSource == null) return;
            AudioClip clip = _sfxEnemyHitCrispClip != null ? _sfxEnemyHitCrispClip : sfxHit;
            if (clip == null) return;
            float prevPitch = sfxSource.pitch;
            sfxSource.pitch = heavy ? Random.Range(0.86f, 0.96f) : Random.Range(1.00f, 1.14f);
            sfxSource.PlayOneShot(clip, heavy ? 0.60f : 0.46f);
            sfxSource.pitch = prevPitch;
        }

        private void HandleItemChanged(string _, int __) => PlaySFX(sfxPickup, 0.45f);
        private void HandleEnemyDefeated(string _) => PlaySFX(sfxHit, 0.65f);

        private void HandleStoryFlagChanged(string flagId, bool value)
        {
            if (!value) return;
            if (flagId == "flag_nv1_completed" || flagId == "flag_ch2_completed" || flagId == "flag_ch3_completed" || flagId == "flag_ch4_completed") PlaySFX(sfxBloom, 0.80f);
            else PlaySFX(sfxUiClick, 0.40f);
        }

        private void HandleStaminaChanged(int current, int max)
        {
            if (current < _lastStamina)
            {
                if (Time.unscaledTime >= _suppressStaminaSlashUntil)
                {
                    int diff = _lastStamina - current;
                    PlaySFX(diff == 2 ? sfxSlash : sfxTool, 0.40f);
                }
            }
            _lastStamina = current;
        }
    }
}
