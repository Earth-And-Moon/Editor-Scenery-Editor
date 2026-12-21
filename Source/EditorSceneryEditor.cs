using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

using KSP.UI.Screens;
using KSP.Localization;



//using GameDatabase;



[KSPAddon(KSPAddon.Startup.EditorAny, false)]
public class EditorSceneryEditor : MonoBehaviour
{
	public bool debug = false;


	public ApplicationLauncherButton toolbarButton;

	public PopupDialog window;

	//public bool windowVisible = false;



	public ConfigNode[] nodes = {};

	public ConfigNode settings;

	public ConfigNode[] vabSceneries = {};
	public ConfigNode[] sphSceneries = {};

	public ConfigNode[] currentSceneries = {};

	public ConfigNode currentScenery;


	public string vabDefaultsName = "EDITORSCENERY_DEFAULTS_VAB";
	public string sphDefaultsName = "EDITORSCENERY_DEFAULTS_SPH";

	public ConfigNode vabDefaults;
	public ConfigNode sphDefaults;


	public string[] stockVabEditorSceneNames = {"VABlvl1", "VABlvl2", "VABlvl3", "VABmodern"};
	public string[] stockVabScenerySceneNames = {"VABscenery"};

	public string[] stockSphEditorSceneNames = {"SPHlvl1", "SPHlvl2", "SPHlvl3", "SPHmodern"};
	public string[] stockSphScenerySceneNames = {"SPHscenery"};

	public VABCamera[] vabCameras = {};
	public SPHCamera[] sphCameras = {};

	public string[] vabEditorNames = {"vab", "any", ""};
	public string[] sphEditorNames = {"sph", "any", ""};

	public string vab = "VAB";
	public string sph = "SPH";

	public string windowID = "editorsceneryeditorwindow";

	public string windowTitle = "#LOC_ESE_window_title";
	public string buttonRefreshTitle = "#LOC_ESE_button_refresh";

	public string unnamedSceneryTitle = "#LOC_ESE_scenery_unnamed";

	public string debugPrefix = "[EditorSceneryEditor]";

	public string iconPath = "EditorSceneryEditor/Assets/icon";

	public GameObject root;

	public GameObject[] gameObjects = {};

	public ConfigNode emptyNode;

	public string rootName = "EditorSceneryRoot";

	public string[] trashRootObjects = {"Sphere"}; // There is a hidden pink sphere in the VABmodern scene, that is not needed and excluded from operations

	public string vabCameraPivotName = "VAB camera pivot";
	public string sphCameraPivotName = "SPH camera pivot";

	public GameObject vabCameraPivot;
	public GameObject sphCameraPivot;

	public static EditorSceneryEditor Instance;

	public string trueString = "true";


	public string defaultSceneryVABFallBack = "default";
	public string defaultScenerySPHFallBack = "default";

	public float editorValidityTimeout = 1f;



	private Coroutine activeApplyEditorSettingsCoroutine;

	private EditorBounds lastEditorBoundsInstance;
	private string lastEditor;

	public void Awake()
	{
		Instance = this;
		GameEvents.onEditorStarted.Add(Refresh);

		GameEvents.onGUIApplicationLauncherReady.Add(OnGUIAppLauncherReady);
		GameEvents.onGUIApplicationLauncherDestroyed.Add(OnGUIAppLauncherDestroyed);
	}

	public void OnDestroy()
	{
		GameEvents.onEditorStarted.Remove(Refresh);

		GameEvents.onGUIApplicationLauncherReady.Remove(OnGUIAppLauncherReady);
		GameEvents.onGUIApplicationLauncherDestroyed.Remove(OnGUIAppLauncherDestroyed);

		OnGUIAppLauncherDestroyed();
	}






	public void OnGUIAppLauncherReady()
	{
		if (toolbarButton == null)
		{
			// Load your 38x38 texture from GameDatabase (omit the file extension)
			Texture2D icon = GameDatabase.Instance.GetTexture(iconPath, false);

			toolbarButton = ApplicationLauncher.Instance.AddModApplication(
				OnToggleOn,
				OnToggleOff,
				null, // onHover
				null, // onHoverOut
				null, // onEnable
				null, // onDisable
				ApplicationLauncher.AppScenes.VAB | ApplicationLauncher.AppScenes.SPH,
				icon
			);
		}
	}

	public void OnGUIAppLauncherDestroyed()
	{
		if (toolbarButton != null)
		{
			ApplicationLauncher.Instance.RemoveModApplication(toolbarButton);
			toolbarButton = null;
		}
		CloseWindow();
	}






	public void OnToggleOn()
	{
		ShowWindow();
	}

	public void OnToggleOff()
	{
		CloseWindow();
	}



	public void ShowWindow()
	{
		if (window == null) BuildWindow();
	}

	public void CloseWindow()
	{
		if (window != null)
		{
			//Window.Dismiss();
			Destroy(window.gameObject);
			window = null;
		}
	}

	public bool RefreshWindow()
	{
		bool wasWindowOpen = IsWindowOpen();

		CloseWindow();

		if (wasWindowOpen) ShowWindow();

		return wasWindowOpen;
	}

	public bool IsWindowOpen()
	{
		return (window != null);
	}











	public void BuildWindow()
	{
		//bool wasWindowOpen = IsWindowOpen;

		CloseWindow();

		List<DialogGUIBase> scrollItems = new List<DialogGUIBase>();
		scrollItems.Add(new DialogGUIContentSizer(ContentSizeFitter.FitMode.Unconstrained, ContentSizeFitter.FitMode.PreferredSize, true));

		int j = currentSceneries.Count();

		for(int i = 0; i < j; i++)
		{
			int idx = i;

			scrollItems.Add(new DialogGUIButton(
				Localizer.Format(currentSceneries[idx].GetValue("title") ?? unnamedSceneryTitle),
				() => ApplyScenery(idx),
				180f,
				30f,
				false
			));
		}

		DialogGUIVerticalLayout mainLayout = new DialogGUIVerticalLayout(
				new DialogGUIScrollList(
					new Vector2(240f, 150f),
					false,
					true,
					new DialogGUIVerticalLayout(
						230f, 0f, 4f, new RectOffset(4, 4, 4, 4), TextAnchor.UpperCenter,
						scrollItems.ToArray()
					)
				),
				new DialogGUIButton(
					Localizer.Format(buttonRefreshTitle),
					Refresh,
					100f,
					30f,
					false
				)
			);

		window = PopupDialog.SpawnPopupDialog(
			new Vector2(0.5f, 0.5f),
			new Vector2(0.5f, 0.5f),
			new MultiOptionDialog(
				windowID,
				"",
				Localizer.Format(windowTitle) + " | " + GetCurrentEditor(),
				HighLogic.UISkin,
				new Rect(0.5f, 0.5f, 250f, 450f),
				mainLayout
			),
			false,
			HighLogic.UISkin,
			false
		);
	}









	public Scene[] GetScenesByName(string sceneName)
	{
		List<Scene> matchingScenes = new List<Scene>();

		for (int i = 0; i < SceneManager.sceneCount; i++)
		{
			Scene scene = SceneManager.GetSceneAt(i);
			if (scene.name == sceneName)
			{
				matchingScenes.Add(scene);
			}
		}

		return matchingScenes.ToArray();
	}

	public Scene? MaintainLastSceneByName(string sceneName)
	{
		Scene[] matchingScenes = GetScenesByName(sceneName);

		if (matchingScenes.Count() > 1)
		{
			for (int i = 0; i < matchingScenes.Count() - 1; i++)
			{
				SceneManager.UnloadSceneAsync(matchingScenes[i]);
			}
			return matchingScenes[matchingScenes.Count() - 1];
		}
		if (matchingScenes.Count() == 1)
		{
			return matchingScenes[0];
		}
		return null;
	}

	public void UnloadScenesByName(string sceneName)
	{
		Scene[] matchingScenes = GetScenesByName(sceneName);

		for (int i = 0; i < matchingScenes.Count(); i++)
		{
			SceneManager.UnloadSceneAsync(matchingScenes[i]);
		}
	}

	public void SetSceneObjectsActive(string sceneName, bool isActive)
	{
		Scene[] scenes = GetScenesByName(sceneName);

		foreach (Scene scene in scenes)
		{
			if (!scene.IsValid() || !scene.isLoaded)
			{
				return;
			}

			foreach (GameObject rootObject in scene.GetRootGameObjects())
			{
				if (!trashRootObjects.Contains(rootObject.name)) rootObject.SetActive(isActive);
			}
		}
	}





	public void Log(object msg)
	{
		if (!debug) return;
		if (msg == null) msg = "null";
		Debug.Log(debugPrefix + " " + msg.ToString());
	}


	public void ApplyDefaultScenery()
	{
		ApplyDefaultScenery(GetCurrentEditor());
	}


	public void ApplyDefaultScenery(string editor)
	{
		if (editor == vab) ApplyScenery(settings.GetValue("defaultSceneryVAB") ?? defaultSceneryVABFallBack, editor);
		if (editor == sph) ApplyScenery(settings.GetValue("defaultScenerySPH") ?? defaultScenerySPHFallBack, editor);
	}

	// unused
	public void ApplyDefaultsScenery(string editor)
	{
		if (editor == vab) ApplyScenery(vabDefaults, editor, false, false);
		if (editor == sph) ApplyScenery(sphDefaults, editor, false, false);
	}

	public ConfigNode GetDefaultsScenery(string editor)
	{
		if (editor == vab) return vabDefaults;
		if (editor == sph) return sphDefaults;
		return emptyNode;
	}



	public bool PRT(object msg)	// print & return true
	{
		Log(msg);
		return true;
	}

	public bool PRA(bool value)	// print & return argument
	{
		Log(value);
		return value;
	}





	public void Refresh()
	{
		Log("Refresh()");





		if (settings == null) settings = emptyNode;

		settings = GameDatabase.Instance.GetConfigNodes("EDITORSCENERYEDITOR_SETTINGS").FirstOrDefault() ?? settings;

		Log("Settings");
		Log(settings);

		debug = (settings.GetValue("debug") ?? "") == trueString;





		currentScenery = null;

		NewRoot();



		//UpdateStockStuff();

		//UpdateStockStuff();

		//UpdateStockStuff();



		emptyNode = new ConfigNode();






		nodes = GameDatabase.Instance.GetConfigNodes("EDITORSCENERY");





		vabDefaults = GameDatabase.Instance.GetConfigNodes(vabDefaultsName).FirstOrDefault() ?? vabDefaults;

		sphDefaults = GameDatabase.Instance.GetConfigNodes(sphDefaultsName).FirstOrDefault() ?? sphDefaults;



		Log("vabDefaults");
		Log(vabDefaults);

		Log("sphDefaults");
		Log(sphDefaults);

		iconPath = settings.GetValue("iconPath") ?? iconPath;

		string editor = GetCurrentEditor();

		GetCameras();









		vabSceneries = Array.FindAll(nodes, node => vabEditorNames.Contains(node.GetValue("editor") ?? "")).ToArray();
		sphSceneries = Array.FindAll(nodes, node => sphEditorNames.Contains(node.GetValue("editor") ?? "")).ToArray();

		Log("Refresh data");
		Log(nodes.Count());
		Log(vabSceneries.Count());
		Log(sphSceneries.Count());
		Log(editor);





		//ApplyScenery(GetSceneriesForEditor(editor)[0], editor);

		currentSceneries = GetSceneriesForEditor(editor);

		ApplyDefaultScenery(editor);

		RefreshWindow();
	}

	public void GetCameras()
	{
		vabCameras = (VABCamera[])UnityEngine.Object.FindObjectsOfTypeAll(typeof(VABCamera));
		sphCameras = (SPHCamera[])UnityEngine.Object.FindObjectsOfTypeAll(typeof(SPHCamera));
	}

	public GameObject NewRoot()
	{
		return NewRoot(true);
	}

	public GameObject NewRoot(bool destroyOld)
	{
		if (destroyOld && root != null)
		{
			foreach(GameObject obj in gameObjects) Destroy(obj);
			Destroy(root);
			gameObjects = new GameObject[0];
		}

		root = new GameObject();
		root.name = rootName;
		root.SetActive(true);
		return root;
	}



	public string GetCurrentEditor()
	{
		if (EditorDriver.editorFacility == EditorFacility.VAB)
		{
			return vab;
		}

		if (EditorDriver.editorFacility == EditorFacility.SPH)
		{
			return sph;
		}

		return "";
	}



	public ConfigNode[] GetSceneriesForEditor(string editor)
	{
		if (editor == vab) return vabSceneries;
		if (editor == sph) return sphSceneries;
		return Array.Empty<ConfigNode>();
	}


	public void ApplyScenery(string name)
	{
		Log("ApplyScenery (string name)");
		Log(name);

		ApplyScenery(name, GetCurrentEditor());
	}

	public void ApplyScenery(int idx)
	{

		Log("ApplyScenery (int idx)");
		Log(idx);

		ConfigNode node = currentSceneries.ElementAtOrDefault(idx);

		if (node == null) return;

		ApplyScenery(node, GetCurrentEditor());
	}

	public void ApplyScenery(string name, string editor)
	{
		Log("ApplyScenery (string name, string editor)");
		Log(name);
		Log(editor);

		ConfigNode[] nodes = GetSceneriesForEditor(editor);

		foreach(ConfigNode node in nodes)
		{
			if((node.GetValue("name") ?? "") == name)
			{
				ApplyScenery(node, editor);
				break;
			}
		}
	}


	public void ApplyScenery(ConfigNode node)
	{
		Log("ApplyScenery (ConfigNode node)");
		Log(node);

		ApplyScenery(node, GetCurrentEditor());
	}


	public void UpdateStockStuff()
	{
		UpdateStockStuff(true, true);
	}

	public void UpdateStockStuff(bool showStockEditorAndScenery)
	{
		UpdateStockStuff(showStockEditorAndScenery, showStockEditorAndScenery);
	}


	public void UpdateStockStuff(bool showStockEditor, bool showStockScenery)
	{
		UpdateStockStuff(showStockEditor, showStockScenery, GetCurrentEditor());
	}

	public void GetCameraPivots()
	{
		if (vabCameraPivot == null) vabCameraPivot = GameObject.Find(vabCameraPivotName);
		if (sphCameraPivot == null) sphCameraPivot = GameObject.Find(sphCameraPivotName);
	}

	public void UpdateCameraPivots(bool showVABCameraPivot = true, bool showSPHCameraPivot = true)
	{
		GetCameraPivots();
		if (vabCameraPivot != null) vabCameraPivot.SetActive(showVABCameraPivot);
		if (sphCameraPivot != null) sphCameraPivot.SetActive(showSPHCameraPivot);
	}

	public void UpdateStockStuff(bool showStockEditor, bool showStockScenery, string editor)
	{
		if (editor == vab)
		{
			UpdateCameraPivots(true, false);

			foreach(string sceneName in stockVabEditorSceneNames)
			{
				SetSceneObjectsActive(sceneName, showStockEditor);
				MaintainLastSceneByName(sceneName);
			}

			foreach(string sceneName in stockVabScenerySceneNames)
			{
				SetSceneObjectsActive(sceneName, showStockScenery);
				MaintainLastSceneByName(sceneName);
			}

			// Unload all SPH sceneries to prevent bugs where they remain visible after switch to VAB
			foreach(string sceneName in stockSphEditorSceneNames)
			{
				UnloadScenesByName(sceneName);
			}

			foreach(string sceneName in stockSphScenerySceneNames)
			{
				UnloadScenesByName(sceneName);
			}
		}

		if (editor == sph)
		{
			UpdateCameraPivots(false, true);

			foreach(string sceneName in stockSphEditorSceneNames)
			{
				SetSceneObjectsActive(sceneName, showStockEditor);
				MaintainLastSceneByName(sceneName);
			}

			foreach(string sceneName in stockSphScenerySceneNames)
			{
				SetSceneObjectsActive(sceneName, showStockScenery);
				MaintainLastSceneByName(sceneName);
			}

			// Unload all VAB sceneries to prevent bugs where they remain visible after switch to SPH
			foreach(string sceneName in stockVabEditorSceneNames)
			{
				UnloadScenesByName(sceneName);
			}

			foreach(string sceneName in stockVabScenerySceneNames)
			{
				UnloadScenesByName(sceneName);
			}
		}
	}

	public string SafeConfigNodeGetValue(ConfigNode node, string name, string def = null)
	{
		if (node == null) return def;
		if (node.HasValue(name))
		{
			return node.GetValue(name);
		}
		return def;
	}



	public void ApplyEditorSettings(ConfigNode settingsNode)
	{
		if (activeApplyEditorSettingsCoroutine != null) StopCoroutine(activeApplyEditorSettingsCoroutine);

		activeApplyEditorSettingsCoroutine = StartCoroutine(_ApplyEditorSettings(settingsNode));
	}



	public IEnumerator _ApplyEditorSettings(ConfigNode settingsNode)
	{
		Log("ApplyEditorSettings (ConfigNode settingsNode)");

		Log("wait for EditorBounds and EditorLogic");

		yield return null; // short delay

		string currentEditor = GetCurrentEditor();

		bool switchedEditor = currentEditor != lastEditor;

		// a LOT of safety guards for both editor switching and normal applications during normal vehicle building

		float timeout = editorValidityTimeout;

		while ( !(

			PRT("WaitUntil() new iteration") &&

			PRT(timeout) &&

			// EditorBounds valid
			PRA(EditorBounds.Instance != null) && 
			PRA(EditorBounds.Instance.gameObject != null) &&

			// EditorLogic valid
			PRA(EditorLogic.fetch != null) &&
			PRA(EditorLogic.fetch.gameObject != null) &&

			// wait for new editor bounds when editor is being switched right now:
			// either editor not switched or editor bounds are new when switched
			(!PRA(switchedEditor) || PRA(EditorBounds.Instance != lastEditorBoundsInstance))

		) && timeout >= 0f)
		{
			timeout -= Time.unscaledDeltaTime;
			yield return null;
		}

		lastEditorBoundsInstance = EditorBounds.Instance;

		lastEditor = currentEditor;

		yield return null; // short delay

		Log("waited for EditorBounds and EditorLogic");

		Log(settingsNode);
		Log(EditorBounds.Instance);
		Log(EditorBounds.Instance.constructionBounds);
		Log(EditorLogic.fetch);
		Log(vabCameras);
		Log(sphCameras);
		Log("End of data");

		if (settingsNode == null) yield break;




		// both editors

		Log(1);

		if (settingsNode.HasValue("cameraMinDistance"))
		{
			float minDistance = float.Parse(settingsNode.GetValue("cameraMinDistance") ?? "1", CultureInfo.InvariantCulture);
			//EditorBounds.Instance.cameraMinDistance = minDistance;
			Array.ForEach(vabCameras, c => c.minDistance = minDistance);
			Array.ForEach(sphCameras, c => c.minDistance = minDistance);
		}

		Log(2);

		if (settingsNode.HasValue("cameraMaxDistance"))
		{
			float maxDistance = float.Parse(settingsNode.GetValue("cameraMaxDistance") ?? "30", CultureInfo.InvariantCulture);
			//EditorBounds.Instance.cameraMaxDistance = maxDistance;
			Array.ForEach(vabCameras, c => c.maxDistance = maxDistance);
			Array.ForEach(sphCameras, c => c.maxDistance = maxDistance);
		}

		Log(3);

		if (settingsNode.HasValue("cameraMinPitch"))
		{
			float minPitch = float.Parse(settingsNode.GetValue("cameraMinPitch") ?? "-1.6", CultureInfo.InvariantCulture);
			Array.ForEach(vabCameras, c => c.minPitch = minPitch);
			Array.ForEach(sphCameras, c => c.minPitch = minPitch);
		}

		Log(4);

		if (settingsNode.HasValue("cameraMaxPitch"))
		{
			float maxPitch = float.Parse(settingsNode.GetValue("cameraMaxPitch") ?? "1.6", CultureInfo.InvariantCulture);
			Array.ForEach(vabCameras, c => c.maxPitch = maxPitch);
			Array.ForEach(sphCameras, c => c.maxPitch = maxPitch);
		}

		Log(5);

		if (settingsNode.HasValue("cameraMinHeight"))
		{
			float minHeight = float.Parse(settingsNode.GetValue("cameraMinHeight") ?? "3", CultureInfo.InvariantCulture);
			Array.ForEach(vabCameras, c => c.minHeight = minHeight);
			Array.ForEach(sphCameras, c => c.minHeight = minHeight);
		}

		Log(6);

		if (settingsNode.HasValue("cameraMaxHeight"))
		{
			float maxHeight = float.Parse(settingsNode.GetValue("cameraMaxHeight") ?? "55", CultureInfo.InvariantCulture);
			Array.ForEach(vabCameras, c => c.maxHeight = maxHeight);
			Array.ForEach(sphCameras, c => c.maxHeight = maxHeight);
		}

		Log(7);

		if (settingsNode.HasValue("constructionBoundsCenter"))
		{
			EditorBounds.Instance.constructionBounds.center = ConfigNode.ParseVector3(settingsNode.GetValue("constructionBoundsCenter") ?? "0, 39, 0");
		}

		Log(8);

		if (settingsNode.HasValue("constructionBoundsExtents"))
		{
			EditorBounds.Instance.constructionBounds.extents = ConfigNode.ParseVector3(settingsNode.GetValue("constructionBoundsExtents") ?? "32, 30, 26");
		}

		Log(9);

		if (settingsNode.HasValue("rootPartSpawnPoint"))
		{
			EditorBounds.Instance.rootPartSpawnPoint = ConfigNode.ParseVector3(settingsNode.GetValue("rootPartSpawnPoint") ?? "0, 15, 0");
		}

		Log(10);

		if (settingsNode.HasValue("vesselRotationEuler"))
		{
			EditorLogic.fetch.vesselRotation = Quaternion.Euler(ConfigNode.ParseVector3(settingsNode.GetValue("vesselRotationEuler") ?? "0, 0, 0"));
		}

		Log(11);

		if (settingsNode.HasValue("vesselRotation"))
		{
			EditorLogic.fetch.vesselRotation = ConfigNode.ParseQuaternion(settingsNode.GetValue("vesselRotation") ?? "0, 0, 0, 1");
		}



		Log(12);









		// SPH exclusive

		if (settingsNode.HasValue("cameraMaxDisplaceX"))
		{
			float maxDisplaceX = float.Parse(settingsNode.GetValue("cameraMaxDisplaceX") ?? "20", CultureInfo.InvariantCulture);
			Array.ForEach(sphCameras, c => c.maxDisplaceX = maxDisplaceX);
		}

		Log(13);

		if (settingsNode.HasValue("cameraMaxDisplaceZ"))
		{
			float maxDisplaceZ = float.Parse(settingsNode.GetValue("cameraMaxDisplaceZ") ?? "35", CultureInfo.InvariantCulture);
			Array.ForEach(sphCameras, c => c.maxDisplaceX = maxDisplaceZ);
		}

		Log(14);

		activeApplyEditorSettingsCoroutine = null;

		Log(15);
	}







	public ConfigNode MergeWithDefaults(ConfigNode defaults, ConfigNode overrides)
	{
		ConfigNode result = new ConfigNode(defaults.name);
		defaults.CopyTo(result);

		if (overrides == null)
			return result;

		// 1. Apply scalar values (override existing keys instead of duplicating)
		foreach (ConfigNode.Value val in overrides.values)
		{
			if (result.HasValue(val.name))
				result.SetValue(val.name, val.value, createIfNotFound: true);
			else
				result.AddValue(val.name, val.value);
		}

		// 2. Merge matching subnodes recursively; append new ones
		foreach (ConfigNode subOverride in overrides.nodes)
		{
			ConfigNode existingSub = result.GetNode(subOverride.name);
			if (existingSub != null)
			{
				ConfigNode mergedSub = MergeWithDefaults(existingSub, subOverride);
				result.RemoveNode(subOverride.name);
				result.AddNode(mergedSub);
			}
			else
			{
				ConfigNode copy = new ConfigNode(subOverride.name);
				subOverride.CopyTo(copy);
				result.AddNode(copy);
			}
		}

		return result;
	}














	public void ApplyScenery(ConfigNode node, string editor, bool applyDefaultsFirst = true, bool updateStockStuff = true)
	{

		Log("ApplyScenery(ConfigNode node, string editor)");
		Log(node);
		Log(editor);

		if (node == null) return;

		//if (applyDefaultsFirst) ApplyDefaultsScenery(editor);



		node = MergeWithDefaults(GetDefaultsScenery(editor), node);
		Log(node);






		NewRoot();

		currentScenery = node;



		if (updateStockStuff) UpdateStockStuff((node.GetValue("hideStockEditor") ?? "").ToLower() != trueString, (node.GetValue("hideStockScenery") ?? "").ToLower() != trueString, editor);
		GetCameraPivots();

		// make sure all values that are not specified here are set to defaults so that values
		// from the previous scenery are not carried over if the new scenery does not define one

		List<GameObject> objects = new List<GameObject>();

		foreach(ConfigNode gameObjectNode in node.GetNodes("GAMEOBJECT"))
		{
			GameObject inst = GameDatabase.Instance.GetModel(gameObjectNode.GetValue("model") ?? "");

			if (inst != null)
			{


				bool requireParentActive = false;

				GameObject parent = root;

				if (gameObjectNode.HasValue("requireParentActive")) requireParentActive = (gameObjectNode.GetValue("requireParentActive") == trueString);

				if (gameObjectNode.HasValue("parent"))
				{
					GameObject p = GameObject.Find(gameObjectNode.GetValue("parent"));

					if (p == null) continue;
					if (requireParentActive && !p.activeSelf) continue;

					parent = p;

				}

				inst.transform.SetParent(parent.transform);



				if (gameObjectNode.HasValue("name")) inst.name = gameObjectNode.GetValue("name") ?? "";

				if (gameObjectNode.HasValue("position")) inst.transform.localPosition = ConfigNode.ParseVector3(gameObjectNode.GetValue("position") ?? "0, 0, 0");
				
				if (gameObjectNode.HasValue("rotationEuler")) inst.transform.localRotation = Quaternion.Euler(
					ConfigNode.ParseVector3(gameObjectNode.GetValue("rotationEuler") ?? "0, 0, 0")
				);

				if (gameObjectNode.HasValue("rotation")) inst.transform.localRotation = ConfigNode.ParseQuaternion(gameObjectNode.GetValue("rotation") ?? "0, 0, 0, 1");

				if (gameObjectNode.HasValue("scale")) inst.transform.localScale = ConfigNode.ParseVector3(gameObjectNode.GetValue("scale") ?? "1, 1, 1");

				inst.SetActive(true);

				objects.Add(inst);
			}
		}

		gameObjects = objects.ToArray();


		ConfigNode settingsNode = node.GetNode("SETTINGS");

		if (settingsNode != null) ApplyEditorSettings(settingsNode);

















		/*

		ConfigNode editorBoundsNode = node.GetNode("SETTINGS") ?? emptyNode;


		// should be editor bounds node not node

		float maxPitch = float.Parse(node.GetValue("cameraMaxPitch") ?? "1.6", CultureInfo.InvariantCulture);
		float minPitch = float.Parse(node.GetValue("cameraMinPitch") ?? "-1.6", CultureInfo.InvariantCulture);
		float startPitch = float.Parse(node.GetValue("cameraStartPitch") ?? "0.286", CultureInfo.InvariantCulture);
		float startHeading = float.Parse(node.GetValue("cameraStartHeading") ?? "1.266", CultureInfo.InvariantCulture);

		float zoomSensitivity = float.Parse(node.GetValue("cameraZoomSensitivity") ?? "0.1", CultureInfo.InvariantCulture);

		float offsetSensitivity = float.Parse(node.GetValue("cameraOffsetSensitivity") ?? "0.1", CultureInfo.InvariantCulture);	// SPH: 1.0797
		float offsetSensitivityAtMinDist = float.Parse(node.GetValue("cameraOffsetSensitivityAtMinDist") ?? "0.1", CultureInfo.InvariantCulture);	// SPH: 0.1
		float offsetSensitivityAtMaxDist = float.Parse(node.GetValue("cameraOffsetSensitivityAtMaxDist") ?? "2", CultureInfo.InvariantCulture);	// SPH: 2.0



		float orbitSensitivity = float.Parse(node.GetValue("cameraOrbitSensitivity") ?? "0.04", CultureInfo.InvariantCulture);

		float sharpness = float.Parse(node.GetValue("cameraSharpness") ?? "8", CultureInfo.InvariantCulture);





		float maxDistance = float.Parse(node.GetValue("cameraMaxDistance") ?? "30", CultureInfo.InvariantCulture);
		float minDistance = float.Parse(node.GetValue("cameraMinDistance") ?? "1", CultureInfo.InvariantCulture);

		float startDistance = float.Parse(node.GetValue("cameraStartDistance") ?? "5", CultureInfo.InvariantCulture);

		Vector3 offsetBoundsCenter = ConfigNode.ParseVector3(node.GetValue("cameraOffsetBoundsCenter") ?? "0, 29, 0");
		Vector3 offsetBoundsExtents = ConfigNode.ParseVector3(node.GetValue("cameraOffsetBoundsExtents") ?? "0, 26, 0");

		EditorBounds.Instance.cameraMaxDistance = maxDistance
		EditorBounds.Instance.cameraMinDistance = minDistance;

		EditorBounds.Instance.cameraOffsetBounds.center = offsetBoundsCenter;
		EditorBounds.Instance.cameraOffsetBounds.extents = offsetBoundsExtents;

		EditorBounds.Instance.cameraStartDistance = startDistance;

		EditorBounds.Instance.constructionBounds.center = ConfigNode.ParseVector3(node.GetValue("constructionBoundsCenter") ?? "0, 39, 0");
		EditorBounds.Instance.constructionBounds.extents = ConfigNode.ParseVector3(node.GetValue("constructionBoundsExtents") ?? "32, 30, 26");

		EditorBounds.Instance.rootPartSpawnPoint = ConfigNode.ParseVector3(node.GetValue("rootPartSpawnPoint") ?? "0, 15, 0");











		foreach(VABCamera cam in vabCameras)
		{
			cam.minDistance = minDistance;
			cam.maxDistance = minDistance;
			cam.startDistance = startDistance;
			cam.caminitialMinDistance = startDistance;

			cam.maxHeight = offsetBoundsCenter.y + offsetBoundsExtents.y;
			cam.minHeight = offsetBoundsCenter.y - offsetBoundsExtents.y;

			cam.maxPitch = maxPitch;
			cam.minPitch = minPitch;
			cam.initialPitch = startPitch;

			cam.initialHeading = startHeading;

			cam.mouseZoomSensitivity = zoomSensitivity;
			cam.offsetSensitivity = offsetSensitivity;
			cam.orbitSensitivity = orbitSensitivity;

			cam.sharpness = sharpness;
		}

		foreach(SPHCamera cam in sphCameras)
		{
			cam.minDistance = minDistance;
			cam.maxDistance = minDistance;
			cam.startDistance = startDistance;
			cam.caminitialMinDistance = startDistance;

			cam.maxHeight = offsetBoundsCenter.y + offsetBoundsExtents.y;
			cam.minHeight = offsetBoundsCenter.y - offsetBoundsExtents.y;

			cam.maxDisplaceX = offsetBoundsCenter.x + offsetBoundsExtents.x;
			cam.maxDisplaceZ = offsetBoundsCenter.z + offsetBoundsExtents.z;

			cam.maxPitch = maxPitch;
			cam.minPitch = minPitch;
			cam.initialPitch = startPitch;

			cam.initialHeading = startHeading;

			cam.mouseZoomSensitivity = zoomSensitivity;
			cam.offsetSensitivity = offsetSensitivity;
			cam.offsetSensitivityAtMinDist = offsetSensitivityAtMinDist;
			cam.offsetSensitivityAtMaxDist = offsetSensitivityAtMaxDist;
			cam.orbitSensitivity = orbitSensitivity;

			cam.sharpness = sharpness;
		}

		*/
	}
}

























