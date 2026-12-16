using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

// Shows an ad before a level when AdSchedule says one is due, and keeps the
// count of level starts in PlayerPrefs.
//
// The ads come from Google AdMob. When the game starts, Google's User Messaging
// Platform asks for consent where the law requires it (in the EU, for
// example), and ads are only loaded once they may be. In the Editor, the plugin
// shows placeholders for both.
public static class Ads
{
	private const string STARTS_KEY = "AdStarts";

	// The game's own Android ad unit; iOS still uses Google's test ad unit. The
	// app IDs are in Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset
	// (Assets > Google Mobile Ads > Settings). Register your own phones as test
	// devices in AdMob: clicking real ads on them can get the account suspended.
#if UNITY_IOS
	private const string INTERSTITIAL_ID = "ca-app-pub-3940256099942544/4411468910";
#else
	private const string INTERSTITIAL_ID = "ca-app-pub-3447797339147191/5542462404";
#endif

	private static bool initialized;
	private static bool loading;
	private static InterstitialAd interstitial;

	// Whether the player must be able to change their consent, which is the
	// case where it was asked. Known once the consent check has answered.
	public static bool HasPrivacyOptions =>
		ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Start()
	{
		// The SDKs call back on their own threads. The plugin's executor runs
		// queued callbacks in its Update; MobileAds.Initialize would create it,
		// but the consent callbacks come before that.
		MobileAdsEventExecutor.Initialize();

		ConsentInformation.Update(new ConsentRequestParameters(), error => OnMainThread(() =>
		{
			if (error != null)
			{
				Debug.LogWarning($"Ads: consent check failed: {error.Message}");
				Initialize();
				return;
			}
			ConsentForm.LoadAndShowConsentFormIfRequired(formError => OnMainThread(() =>
			{
				if (formError != null)
				{
					Debug.LogWarning($"Ads: consent form failed: {formError.Message}");
				}
				Initialize();
			}));
		}));

		// Consent given in an earlier session counts at once.
		Initialize();
	}

	private static void OnMainThread(Action action)
	{
		MobileAdsEventExecutor.ExecuteInUpdate(action);
	}

	// Starts the ad SDK, but only once ads may be requested.
	private static void Initialize()
	{
		if (initialized || !ConsentInformation.CanRequestAds())
		{
			return;
		}
		initialized = true;
		MobileAds.Initialize(_ => OnMainThread(Load));
	}

	private static void Load()
	{
		if (!initialized || loading || interstitial != null)
		{
			return;
		}
		loading = true;
		InterstitialAd.Load(INTERSTITIAL_ID, new AdRequest(), (ad, error) => OnMainThread(() =>
		{
			loading = false;
			if (error != null || ad == null)
			{
				Debug.LogWarning($"Ads: no ad loaded: {error?.GetMessage()}");
				return;
			}
			interstitial = ad;
			// Load the next one as soon as this one is used up.
			ad.OnAdFullScreenContentClosed += () => OnMainThread(Discard);
			ad.OnAdFullScreenContentFailed += _ => OnMainThread(Discard);
		}));
	}

	private static void Discard()
	{
		interstitial?.Destroy();
		interstitial = null;
		Load();
	}

	public static void StartLevel(int pack)
	{
		AdSchedule schedule = new(PlayerPrefs.GetInt(STARTS_KEY, 0));
		if (schedule.StartLevel(pack))
		{
			if (interstitial != null && interstitial.CanShowAd())
			{
				interstitial.Show();
				schedule.AdShown();
			}
			else
			{
				// For example after being offline: try again for the next start.
				Load();
			}
		}
		PlayerPrefs.SetInt(STARTS_KEY, schedule.Starts);
		PlayerPrefs.Save();
	}

	// Lets the player change their consent.
	public static void ShowPrivacyOptions()
	{
		ConsentForm.ShowPrivacyOptionsForm(error => OnMainThread(() =>
		{
			if (error != null)
			{
				Debug.LogWarning($"Ads: privacy options failed: {error.Message}");
			}
			Initialize();
		}));
	}

	public static void Reset()
	{
		PlayerPrefs.DeleteKey(STARTS_KEY);
		PlayerPrefs.Save();
	}
}
