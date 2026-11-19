using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace Majinfwork.World {
    /// <summary>
    /// The PSO recorder of development builds: F11 opens a small UI Toolkit panel (top right of the screen) that records
    /// every graphics state drawn while recording and saves them as a .graphicsstate for a PSOWarmupConfig. Nothing is
    /// made until F11 first opens it, and a closed panel's document is disabled, so it costs no UI work (an OnGUI would
    /// run Unity's IMGUI pass every frame, open or not).
    /// </summary>
    internal class PSORecordingOverlay : MonoBehaviour {
        private bool recording;
        private GraphicsStateCollection recordingCollection;

        private PanelSettings panelSettings;
        private UIDocument document;
        private Button startButton;
        private VisualElement recordingGroup;
        private Label variantsLabel;
        private int shownVariants = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate() {
            if (!Debug.isDebugBuild) return;

            var go = new GameObject("PSORecordingOverlay");
            go.AddComponent<PSORecordingOverlay>();
            DontDestroyOnLoad(go);
        }

        private void Update() {
#if ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard[UnityEngine.InputSystem.Key.F11].wasPressedThisFrame)
                SetVisible(document == null || !document.enabled);
#else
            if (Input.GetKeyDown(KeyCode.F11))
                SetVisible(document == null || !document.enabled);
#endif

            if (recording && document != null && document.enabled && recordingCollection.variantCount != shownVariants) {
                shownVariants = recordingCollection.variantCount;
                variantsLabel.text = $"Variants: {shownVariants}";
            }
        }

        private void SetVisible(bool visible) {
            if (!visible) {
                document.enabled = false;
                return;
            }

            if (document == null) {
                panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
                panelSettings.name = "PSORecorderPanelSettings";
                panelSettings.scaleMode = PanelScaleMode.ConstantPixelSize;
                panelSettings.sortingOrder = 10002;
                document = gameObject.AddComponent<UIDocument>();
                document.panelSettings = panelSettings;
            } else {
                document.enabled = true;
            }

            // An enabled document starts from an empty root: the panel is built each time it opens.
            Build(document.rootVisualElement);
            ShowState();
        }

        private void Build(VisualElement root) {
            var box = new VisualElement {
                style = {
                    position = Position.Absolute,
                    top = 10,
                    right = 10,
                    width = 220,
                    paddingLeft = 10,
                    paddingRight = 10,
                    paddingTop = 6,
                    paddingBottom = 10,
                    backgroundColor = new Color(0f, 0f, 0f, 0.75f),
                    borderTopLeftRadius = 4,
                    borderTopRightRadius = 4,
                    borderBottomLeftRadius = 4,
                    borderBottomRightRadius = 4
                }
            };

            box.Add(new Label("PSO Recorder") {
                style = { color = Color.white, unityTextAlign = TextAnchor.MiddleCenter, marginBottom = 6 }
            });

            startButton = MakeButton("Start Recording", StartRecording);
            box.Add(startButton);

            recordingGroup = new VisualElement();
            recordingGroup.Add(new Label("\u25CF REC") { style = { color = Color.red, marginBottom = 4 } });
            variantsLabel = new Label { style = { color = Color.white, marginBottom = 6 } };
            recordingGroup.Add(variantsLabel);
            recordingGroup.Add(MakeButton("Stop & Save", StopAndSave));
            box.Add(recordingGroup);

            root.Add(box);
            shownVariants = -1;
        }

        private static Button MakeButton(string text, System.Action clicked) {
            return new Button(clicked) {
                text = text,
                style = {
                    height = 24,
                    color = Color.white,
                    unityTextAlign = TextAnchor.MiddleCenter,
                    backgroundColor = new Color(1f, 1f, 1f, 0.15f),
                    borderTopWidth = 0,
                    borderBottomWidth = 0,
                    borderLeftWidth = 0,
                    borderRightWidth = 0,
                    borderTopLeftRadius = 3,
                    borderTopRightRadius = 3,
                    borderBottomLeftRadius = 3,
                    borderBottomRightRadius = 3
                }
            };
        }

        /// <summary>The start button while idle; the REC mark, the variant count and the save button while recording.</summary>
        private void ShowState() {
            startButton.style.display = recording ? DisplayStyle.None : DisplayStyle.Flex;
            recordingGroup.style.display = recording ? DisplayStyle.Flex : DisplayStyle.None;
            if (recording) {
                shownVariants = recordingCollection.variantCount;
                variantsLabel.text = $"Variants: {shownVariants}";
            }
        }

        private void StartRecording() {
            if (recording) return;

            recordingCollection = new GraphicsStateCollection();
            recordingCollection.BeginTrace();
            recording = true;
            ShowState();
        }

        private void StopAndSave() {
            if (!recording || recordingCollection == null) return;

            recordingCollection.EndTrace();
            recording = false;

            var dir = System.IO.Path.Combine(Application.persistentDataPath, "RecordedPSO");
            System.IO.Directory.CreateDirectory(dir);
            var timestamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
            // .graphicsstate is the extension the editor imports as a GraphicsStateCollection (for a PSOWarmupConfig).
            var path = System.IO.Path.Combine(dir, $"pso_{timestamp}.graphicsstate");

            recordingCollection.SaveToFile(path);
            Debug.Log($"[PSORecordingOverlay] Saved PSO collection ({recordingCollection.variantCount} variants) to: {path}");
            recordingCollection = null;
            ShowState();
        }

        private void OnDestroy() {
            if (recording && recordingCollection != null) {
                recordingCollection.EndTrace();
                recording = false;
            }

            if (panelSettings != null) {
                Destroy(panelSettings);
            }
        }
    }
}
