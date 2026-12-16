using UnityEngine;
using System.Collections;

namespace SlimUI.ModernMenu{
	public class CheckMusicVolume : MonoBehaviour {
		public void  Start (){
			// remember volume level from last time (full volume on first launch)
			GetComponent<AudioSource>().volume = PlayerPrefs.GetFloat("MusicVolume", 1f);
		}

		public void UpdateVolume (){
			GetComponent<AudioSource>().volume = PlayerPrefs.GetFloat("MusicVolume", 1f);
		}
	}
}