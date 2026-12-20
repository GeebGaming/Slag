using UnityEngine;

namespace CrashCrew
{
	public class AudioMan : MonoBehaviour
	{
		private static AudioMan I;

		private AudioSource[] pool;

		private int next;

		private AudioSource ui;

		private AudioSource music;

		private string track;

		public static float MusicVol
		{
			get
			{
				return PlayerPrefs.GetFloat("music", 0.55f);
			}
			set
			{
				PlayerPrefs.SetFloat("music", value);
			}
		}

		public static float MasterVol
		{
			get
			{
				return PlayerPrefs.GetFloat("master", 0.8f);
			}
			set
			{
				PlayerPrefs.SetFloat("master", value);
				AudioListener.volume = value;
			}
		}

		public static void Create()
		{
			if (I == null)
			{
				I = new GameObject("Audio").AddComponent<AudioMan>();
			}
		}

		private void Awake()
		{
			I = this;
			AudioListener.volume = MasterVol;
			pool = new AudioSource[28];
			for (int i = 0; i < pool.Length; i++)
			{
				pool[i] = Src(1f);
				pool[i].minDistance = 9f;
				pool[i].rolloffMode = AudioRolloffMode.Linear;
				pool[i].dopplerLevel = 0f;
			}
			ui = Src(0f);
			ui.ignoreListenerPause = true;
			music = Src(0f);
			music.loop = true;
			music.ignoreListenerPause = true;
		}

		private AudioSource Src(float blend)
		{
			GameObject obj = new GameObject("src");
			obj.transform.SetParent(base.transform);
			AudioSource audioSource = obj.AddComponent<AudioSource>();
			audioSource.playOnAwake = false;
			audioSource.spatialBlend = blend;
			return audioSource;
		}

		private void Update()
		{
			music.volume = Mathf.MoveTowards(music.volume, MusicVol * 0.6f, Time.unscaledDeltaTime);
		}

		public static void Play(string n, Vector3 p, float vol = 1f, float pitch = 1f, float range = 95f)
		{
			if (!(I == null))
			{
				AudioClip audioClip = Assets.Sfx(n);
				if (!(audioClip == null))
				{
					AudioSource obj = I.pool[I.next = (I.next + 1) % I.pool.Length];
					obj.Stop();
					obj.transform.position = p;
					obj.clip = audioClip;
					obj.volume = vol;
					obj.pitch = pitch;
					obj.maxDistance = range;
					obj.Play();
				}
			}
		}

		public static void UI(string n, float vol = 0.7f)
		{
			if (!(I == null))
			{
				AudioClip audioClip = Assets.Sfx(n);
				if (audioClip != null)
				{
					I.ui.PlayOneShot(audioClip, vol);
				}
			}
		}

		public static void Music(string n)
		{
			if (!(I == null) && !(I.track == n))
			{
				I.track = n;
				I.music.clip = Assets.Sfx(n);
				I.music.volume = 0f;
				if ((bool)I.music.clip)
				{
					I.music.Play();
				}
			}
		}

		public static AudioSource Loop(GameObject go, string n, float range = 60f)
		{
			AudioSource audioSource = go.AddComponent<AudioSource>();
			audioSource.clip = Assets.Sfx(n);
			audioSource.loop = true;
			audioSource.spatialBlend = 1f;
			audioSource.minDistance = 6f;
			audioSource.maxDistance = range;
			audioSource.rolloffMode = AudioRolloffMode.Linear;
			audioSource.dopplerLevel = 0.3f;
			audioSource.volume = 0f;
			audioSource.Play();
			audioSource.time = Random.value * 0.9f;
			return audioSource;
		}
	}
}
