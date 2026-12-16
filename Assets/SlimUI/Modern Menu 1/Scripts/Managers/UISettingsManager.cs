using UnityEngine;
using System.Collections;
using UnityEngine.UI;
using TMPro;

namespace SlimUI.ModernMenu{
	public class UISettingsManager : MonoBehaviour {

		public enum Platform {Desktop, Mobile};
		public Platform platform;
		// toggle buttons
		[Header("MOBILE SETTINGS")]
		public GameObject mobileSFXtext;
		public GameObject mobileMusictext;
		public GameObject mobileShadowofftextLINE;
		public GameObject mobileShadowlowtextLINE;
		public GameObject mobileShadowhightextLINE;

		[Header("VIDEO SETTINGS")]
		public GameObject fullscreentext;
		public GameObject ambientocclusiontext;
		public GameObject shadowofftextLINE;
		public GameObject shadowlowtextLINE;
		public GameObject shadowhightextLINE;
		public GameObject aaofftextLINE;
		public GameObject aa2xtextLINE;
		public GameObject aa4xtextLINE;
		public GameObject aa8xtextLINE;
		public GameObject vsynctext;
		public GameObject motionblurtext;
		public GameObject texturelowtextLINE;
		public GameObject texturemedtextLINE;
		public GameObject texturehightextLINE;
		public GameObject cameraeffectstext; 

		[Header("GAME SETTINGS")]
		public GameObject showhudtext;
		public GameObject tooltipstext;
		public GameObject difficultynormaltext;
		public GameObject difficultynormaltextLINE;
		public GameObject difficultyhardcoretext;
		public GameObject difficultyhardcoretextLINE;

		[Header("CONTROLS SETTINGS")]
		public GameObject invertmousetext;

		// sliders
		public GameObject musicSlider;
		public GameObject sensitivityXSlider;
		public GameObject sensitivityYSlider;
		public GameObject mouseSmoothSlider;

		private float sliderValueXSensitivity = 0.0f;
		private float sliderValueYSensitivity = 0.0f;
		private float sliderValueSmoothing = 0.0f;
		

		public void  Start (){
			// check difficulty
			// The game reads difficulty from SaveMenu's key, so show that one.
			if(!SaveMenu.IsHardcore()){
				Show(difficultynormaltextLINE, true);
				Show(difficultyhardcoretextLINE, false);
			}
			else
			{
				Show(difficultyhardcoretextLINE, true);
				Show(difficultynormaltextLINE, false);
			}

			// check slider values
			SetSlider(musicSlider, PlayerPrefs.GetFloat("MusicVolume", 1f));
			// Mouse sensitivity sliders are loaded and saved by SaveMenu (the keys the camera reads).
			SetSlider(mouseSmoothSlider, PlayerPrefs.GetFloat("MouseSmoothing"));

			// check full screen
			if(Screen.fullScreen == true){
				SetText(fullscreentext, "on");
			}
			else if(Screen.fullScreen == false){
				SetText(fullscreentext, "off");
			}

			// check hud value
			if(PlayerPrefs.GetInt("ShowHUD")==0){
				SetText(showhudtext, "off");
			}
			else{
				SetText(showhudtext, "on");
			}

			// check tool tip value
			if(PlayerPrefs.GetInt("ToolTips")==0){
				SetText(tooltipstext, "off");
			}
			else{
				SetText(tooltipstext, "on");
			}

			// check shadow distance/enabled
			if(platform == Platform.Desktop && PlayerPrefs.HasKey("Shadows")){
				if(PlayerPrefs.GetInt("Shadows") == 0){
					QualitySettings.shadowCascades = 0;
					QualitySettings.shadowDistance = 0;
					Show(shadowofftextLINE, true);
					Show(shadowlowtextLINE, false);
					Show(shadowhightextLINE, false);
				}
				else if(PlayerPrefs.GetInt("Shadows") == 1){
					QualitySettings.shadowCascades = 2;
					QualitySettings.shadowDistance = 75;
					Show(shadowofftextLINE, false);
					Show(shadowlowtextLINE, true);
					Show(shadowhightextLINE, false);
				}
				else if(PlayerPrefs.GetInt("Shadows") == 2){
					QualitySettings.shadowCascades = 4;
					QualitySettings.shadowDistance = 500;
					Show(shadowofftextLINE, false);
					Show(shadowlowtextLINE, false);
					Show(shadowhightextLINE, true);
				}
			}else if(platform == Platform.Mobile && PlayerPrefs.HasKey("MobileShadows")){
				if(PlayerPrefs.GetInt("MobileShadows") == 0){
					QualitySettings.shadowCascades = 0;
					QualitySettings.shadowDistance = 0;
					Show(mobileShadowofftextLINE, true);
					Show(mobileShadowlowtextLINE, false);
					Show(mobileShadowhightextLINE, false);
				}
				else if(PlayerPrefs.GetInt("MobileShadows") == 1){
					QualitySettings.shadowCascades = 2;
					QualitySettings.shadowDistance = 75;
					Show(mobileShadowofftextLINE, false);
					Show(mobileShadowlowtextLINE, true);
					Show(mobileShadowhightextLINE, false);
				}
				else if(PlayerPrefs.GetInt("MobileShadows") == 2){
					QualitySettings.shadowCascades = 4;
					QualitySettings.shadowDistance = 100;
					Show(mobileShadowofftextLINE, false);
					Show(mobileShadowlowtextLINE, false);
					Show(mobileShadowhightextLINE, true);
				}
			}


			// check vsync
			if(QualitySettings.vSyncCount == 0){
				SetText(vsynctext, "off");
			}
			else if(QualitySettings.vSyncCount == 1){
				SetText(vsynctext, "on");
			}

			// check mouse inverse
			if(PlayerPrefs.GetInt("Inverted")==0){
				SetText(invertmousetext, "off");
			}
			else if(PlayerPrefs.GetInt("Inverted")==1){
				SetText(invertmousetext, "on");
			}

			// check motion blur
			if(PlayerPrefs.GetInt("MotionBlur")==0){
				SetText(motionblurtext, "off");
			}
			else if(PlayerPrefs.GetInt("MotionBlur")==1){
				SetText(motionblurtext, "on");
			}

			// check ambient occlusion
			if(PlayerPrefs.GetInt("AmbientOcclusion")==0){
				SetText(ambientocclusiontext, "off");
			}
			else if(PlayerPrefs.GetInt("AmbientOcclusion")==1){
				SetText(ambientocclusiontext, "on");
			}

			// check texture quality (only if the player saved a choice)
			if(!PlayerPrefs.HasKey("Textures")){
				// nothing saved yet: keep the project's quality settings
			}
			else if(PlayerPrefs.GetInt("Textures") == 0){
				QualitySettings.globalTextureMipmapLimit = 2;
				Show(texturelowtextLINE, true);
				Show(texturemedtextLINE, false);
				Show(texturehightextLINE, false);
			}
			else if(PlayerPrefs.GetInt("Textures") == 1){
				QualitySettings.globalTextureMipmapLimit = 1;
				Show(texturelowtextLINE, false);
				Show(texturemedtextLINE, true);
				Show(texturehightextLINE, false);
			}
			else if(PlayerPrefs.GetInt("Textures") == 2){
				QualitySettings.globalTextureMipmapLimit = 0;
				Show(texturelowtextLINE, false);
				Show(texturemedtextLINE, false);
				Show(texturehightextLINE, true);
			}
		}

		public void Update (){
			sliderValueXSensitivity = SliderValue(sensitivityXSlider, sliderValueXSensitivity);
			sliderValueYSensitivity = SliderValue(sensitivityYSlider, sliderValueYSensitivity);
			sliderValueSmoothing = SliderValue(mouseSmoothSlider, sliderValueSmoothing);
		}

		public void FullScreen (){
			Screen.fullScreen = !Screen.fullScreen;

			if(Screen.fullScreen == true){
				SetText(fullscreentext, "on");
			}
			else if(Screen.fullScreen == false){
				SetText(fullscreentext, "off");
			}
		}

		public void MusicSlider (){
			PlayerPrefs.SetFloat("MusicVolume", SliderValue(musicSlider, PlayerPrefs.GetFloat("MusicVolume", 1f)));
		}

		public void SensitivityXSlider (){
			PlayerPrefs.SetFloat("XSensitivity", sliderValueXSensitivity);
		}

		public void SensitivityYSlider (){
			PlayerPrefs.SetFloat("YSensitivity", sliderValueYSensitivity);
		}

		public void SensitivitySmoothing (){
			PlayerPrefs.SetFloat("MouseSmoothing", sliderValueSmoothing);
			Debug.Log(PlayerPrefs.GetFloat("MouseSmoothing"));
		}

		// the playerprefs variable that is checked to enable hud while in game
		public void ShowHUD (){
			if(PlayerPrefs.GetInt("ShowHUD")==0){
				PlayerPrefs.SetInt("ShowHUD",1);
				SetText(showhudtext, "on");
			}
			else if(PlayerPrefs.GetInt("ShowHUD")==1){
				PlayerPrefs.SetInt("ShowHUD",0);
				SetText(showhudtext, "off");
			}
		}

		// the playerprefs variable that is checked to enable mobile sfx while in game
		public void MobileSFXMute (){
			if(PlayerPrefs.GetInt("Mobile_MuteSfx")==0){
				PlayerPrefs.SetInt("Mobile_MuteSfx",1);
				SetText(mobileSFXtext, "on");
			}
			else if(PlayerPrefs.GetInt("Mobile_MuteSfx")==1){
				PlayerPrefs.SetInt("Mobile_MuteSfx",0);
				SetText(mobileSFXtext, "off");
			}
		}

		public void MobileMusicMute (){
			if(PlayerPrefs.GetInt("Mobile_MuteMusic")==0){
				PlayerPrefs.SetInt("Mobile_MuteMusic",1);
				SetText(mobileMusictext, "on");
			}
			else if(PlayerPrefs.GetInt("Mobile_MuteMusic")==1){
				PlayerPrefs.SetInt("Mobile_MuteMusic",0);
				SetText(mobileMusictext, "off");
			}
		}

		// show tool tips like: 'How to Play' control pop ups
		public void ToolTips (){
			if(PlayerPrefs.GetInt("ToolTips")==0){
				PlayerPrefs.SetInt("ToolTips",1);
				SetText(tooltipstext, "on");
			}
			else if(PlayerPrefs.GetInt("ToolTips")==1){
				PlayerPrefs.SetInt("ToolTips",0);
				SetText(tooltipstext, "off");
			}
		}

		public void NormalDifficulty (){
			Show(difficultyhardcoretextLINE, false);
			Show(difficultynormaltextLINE, true);
			PlayerPrefs.SetInt("NormalDifficulty",1);
			PlayerPrefs.SetInt("HardCoreDifficulty",0);
		}

		public void HardcoreDifficulty (){
			Show(difficultyhardcoretextLINE, true);
			Show(difficultynormaltextLINE, false);
			PlayerPrefs.SetInt("NormalDifficulty",0);
			PlayerPrefs.SetInt("HardCoreDifficulty",1);
		}

		public void ShadowsOff (){
			PlayerPrefs.SetInt("Shadows",0);
			QualitySettings.shadowCascades = 0;
			QualitySettings.shadowDistance = 0;
			Show(shadowofftextLINE, true);
			Show(shadowlowtextLINE, false);
			Show(shadowhightextLINE, false);
		}

		public void ShadowsLow (){
			PlayerPrefs.SetInt("Shadows",1);
			QualitySettings.shadowCascades = 2;
			QualitySettings.shadowDistance = 75;
			Show(shadowofftextLINE, false);
			Show(shadowlowtextLINE, true);
			Show(shadowhightextLINE, false);
		}

		public void ShadowsHigh (){
			PlayerPrefs.SetInt("Shadows",2);
			QualitySettings.shadowCascades = 4;
			QualitySettings.shadowDistance = 500;
			Show(shadowofftextLINE, false);
			Show(shadowlowtextLINE, false);
			Show(shadowhightextLINE, true);
		}

		public void MobileShadowsOff (){
			PlayerPrefs.SetInt("MobileShadows",0);
			QualitySettings.shadowCascades = 0;
			QualitySettings.shadowDistance = 0;
			Show(mobileShadowofftextLINE, true);
			Show(mobileShadowlowtextLINE, false);
			Show(mobileShadowhightextLINE, false);
		}

		public void MobileShadowsLow (){
			PlayerPrefs.SetInt("MobileShadows",1);
			QualitySettings.shadowCascades = 2;
			QualitySettings.shadowDistance = 75;
			Show(mobileShadowofftextLINE, false);
			Show(mobileShadowlowtextLINE, true);
			Show(mobileShadowhightextLINE, false);
		}

		public void MobileShadowsHigh (){
			PlayerPrefs.SetInt("MobileShadows",2);
			QualitySettings.shadowCascades = 4;
			QualitySettings.shadowDistance = 500;
			Show(mobileShadowofftextLINE, false);
			Show(mobileShadowlowtextLINE, false);
			Show(mobileShadowhightextLINE, true);
		}

		public void vsync (){
			if(QualitySettings.vSyncCount == 0){
				QualitySettings.vSyncCount = 1;
				SetText(vsynctext, "on");
			}
			else if(QualitySettings.vSyncCount == 1){
				QualitySettings.vSyncCount = 0;
				SetText(vsynctext, "off");
			}
		}

		public void InvertMouse (){
			if(PlayerPrefs.GetInt("Inverted")==0){
				PlayerPrefs.SetInt("Inverted",1);
				SetText(invertmousetext, "on");
			}
			else if(PlayerPrefs.GetInt("Inverted")==1){
				PlayerPrefs.SetInt("Inverted",0);
				SetText(invertmousetext, "off");
			}
		}

		public void MotionBlur (){
			if(PlayerPrefs.GetInt("MotionBlur")==0){
				PlayerPrefs.SetInt("MotionBlur",1);
				SetText(motionblurtext, "on");
			}
			else if(PlayerPrefs.GetInt("MotionBlur")==1){
				PlayerPrefs.SetInt("MotionBlur",0);
				SetText(motionblurtext, "off");
			}
		}

		public void AmbientOcclusion (){
			if(PlayerPrefs.GetInt("AmbientOcclusion")==0){
				PlayerPrefs.SetInt("AmbientOcclusion",1);
				SetText(ambientocclusiontext, "on");
			}
			else if(PlayerPrefs.GetInt("AmbientOcclusion")==1){
				PlayerPrefs.SetInt("AmbientOcclusion",0);
				SetText(ambientocclusiontext, "off");
			}
		}

		public void CameraEffects (){
			if(PlayerPrefs.GetInt("CameraEffects")==0){
				PlayerPrefs.SetInt("CameraEffects",1);
				SetText(cameraeffectstext, "on");
			}
			else if(PlayerPrefs.GetInt("CameraEffects")==1){
				PlayerPrefs.SetInt("CameraEffects",0);
				SetText(cameraeffectstext, "off");
			}
		}

		public void TexturesLow (){
			PlayerPrefs.SetInt("Textures",0);
			QualitySettings.globalTextureMipmapLimit = 2;
			Show(texturelowtextLINE, true);
			Show(texturemedtextLINE, false);
			Show(texturehightextLINE, false);
		}

		public void TexturesMed (){
			PlayerPrefs.SetInt("Textures",1);
			QualitySettings.globalTextureMipmapLimit = 1;
			Show(texturelowtextLINE, false);
			Show(texturemedtextLINE, true);
			Show(texturehightextLINE, false);
		}

		public void TexturesHigh (){
			PlayerPrefs.SetInt("Textures",2);
			QualitySettings.globalTextureMipmapLimit = 0;
			Show(texturelowtextLINE, false);
			Show(texturemedtextLINE, false);
			Show(texturehightextLINE, true);
		}

		// Some option widgets were removed from the menu, so every reference may be empty.
		static void SetText(GameObject go, string value){
			if(go == null) return;
			var t = go.GetComponent<TMP_Text>();
			if(t != null) t.text = value;
		}

		static void Show(GameObject go, bool visible){
			if(go != null) go.SetActive(visible);
		}

		static void SetSlider(GameObject go, float value){
			if(go == null) return;
			var s = go.GetComponent<Slider>();
			if(s != null) s.value = value;
		}

		static float SliderValue(GameObject go, float fallback){
			if(go == null) return fallback;
			var s = go.GetComponent<Slider>();
			return s != null ? s.value : fallback;
		}
	}
}