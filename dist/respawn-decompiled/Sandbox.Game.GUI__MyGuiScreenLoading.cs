using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading;
using Sandbox.AppCode;
using Sandbox.Engine.Multiplayer;
using Sandbox.Engine.Networking;
using Sandbox.Engine.Platform;
using Sandbox.Engine.Utils;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.Screens;
using Sandbox.Game.Screens.Helpers;
using Sandbox.Game.World;
using Sandbox.Graphics;
using Sandbox.Graphics.GUI;
using VRage;
using VRage.Audio;
using VRage.Input;
using VRage.Library.Utils;
using VRage.Utils;
using VRageMath;
using VRageRender;

namespace Sandbox.Game.Gui;

public class MyGuiScreenLoading : MyGuiScreenBase
{
	public static readonly int STREAMING_TIMEOUT = 900;

	public static MyGuiScreenLoading Static;

	private MyGuiScreenBase m_screenToLoad;

	private readonly MyGuiScreenGamePlay m_screenToUnload;

	private string m_backgroundScreenTexture;

	private string m_backgroundTextureFromConstructor;

	private string m_customTextFromConstructor;

	private string m_rotatingWheelTexture;

	private MyLoadingScreenText m_currentText;

	private MyGuiControlMultilineText m_multiTextControl;

	private StringBuilder m_authorWithDash;

	private MyGuiControlDlcBadgeWall m_badgeWall;

	private MyGuiControlRotatingWheel m_wheel;

	private bool m_exceptionDuringLoad;

	public static string LastBackgroundTexture;

	public Action OnLoadingXMLAllowed;

	public static int m_currentTextIdx = 0;

	private volatile bool m_loadInDrawFinished;

	private bool m_loadFinished;

	private bool m_runLoadEnded;

	private bool m_isStreamed;

	private int m_streamingTimeout;

	private float m_progress;

	private int m_displayProgress;

	private float m_localProgress;

	private float m_localTotal;

	private float m_localProgressDelta;

	private float m_localProgressMin;

	private string m_font = "LoadingScreen";

	private bool m_closed;

	private Rectangle? m_backgroundRectangle;

	private bool m_isUltrawide;

	private MyTimeSpan m_loadingTimeStart;

	private static Dictionary<LoadingProgress, float> _progressMap = new Dictionary<LoadingProgress, float>
	{
		[LoadingProgress.PROGRESS_STEP1] = 0.01f,
		[LoadingProgress.PROGRESS_STEP2] = 0.05f,
		[LoadingProgress.PROGRESS_STEP2_1_BEFORE_COMPILE_SCRIPTS] = 0.05f,
		[LoadingProgress.PROGRESS_STEP2_2_AFTER_COMPILE_SCRIPTS] = 0.2f,
		[LoadingProgress.PROGRESS_STEP2_3_LOAD_DEFINITIONS] = 0.26f,
		[LoadingProgress.PROGRESS_STEP2_4_POST_LOAD_DEFINITIONS] = 0.26f,
		[LoadingProgress.PROGRESS_STEP2_5_BEFORE_LOAD_VOXELS] = 0.3f,
		[LoadingProgress.PROGRESS_STEP2_6_AFTER_LOAD_VOXELS] = 0.4f,
		[LoadingProgress.PROGRESS_STEP2_6_AFTER_LOAD_GAME_DEFINITION] = 0.44f,
		[LoadingProgress.PROGRESS_STEP3] = 0.45f,
		[LoadingProgress.PROGRESS_STEP4] = 0.5f,
		[LoadingProgress.PROGRESS_STEP5] = 0.9f,
		[LoadingProgress.PROGRESS_STEP6] = 0.91f,
		[LoadingProgress.PROGRESS_STEP7] = 0.92f,
		[LoadingProgress.PROGRESS_STEP8] = 0.93f,
		[LoadingProgress.PROGRESS_STEP9] = 0.99f,
		[LoadingProgress.PROGRESS_STEP10] = 1f
	};

	public event Action<double> OnScreenLoadingFinished;

	public MyGuiScreenLoading(MyGuiScreenBase screenToLoad, MyGuiScreenGamePlay screenToUnload, string textureFromConstructor, string customText = null)
		: base(Vector2.Zero)
	{
		CanBeHidden = false;
		m_isTopMostScreen = true;
		MyLoadingPerformance.Instance.StartTiming();
		Static = this;
		m_screenToLoad = screenToLoad;
		m_screenToUnload = screenToUnload;
		m_closeOnEsc = false;
		DrawMouseCursor = false;
		m_loadInDrawFinished = false;
		m_drawEvenWithoutFocus = true;
		m_currentText = MyLoadingScreenText.GetRandomText();
		m_isFirstForUnload = true;
		MyGuiSandbox.SetMouseCursorVisibility(visible: false);
		m_rotatingWheelTexture = "Textures\\GUI\\screens\\screen_loading_wheel_loading_screen.dds";
		m_backgroundTextureFromConstructor = textureFromConstructor;
		m_customTextFromConstructor = customText;
		m_loadFinished = false;
		if (m_screenToLoad != null)
		{
			MySandboxGame.IsUpdateReady = false;
			MySandboxGame.AreClipmapsReady = !Sync.IsServer || Sandbox.Engine.Platform.Game.IsDedicated || MyExternalAppBase.Static != null;
			MySandboxGame.RenderTasksFinished = Sandbox.Engine.Platform.Game.IsDedicated || MyExternalAppBase.Static != null;
		}
		m_authorWithDash = new StringBuilder();
		RecreateControls(constructor: true);
		MyInput.Static.EnableInput(enable: false);
		if (Sync.IsServer || Sandbox.Engine.Platform.Game.IsDedicated || MyMultiplayer.Static == null)
		{
			m_isStreamed = true;
		}
		else
		{
			MyMultiplayer.Static.LocalRespawnRequested += OnLocalRespawnRequested;
		}
		MySession.LoadingStep = (Action<LoadingProgress>)Delegate.Combine(MySession.LoadingStep, new Action<LoadingProgress>(SetProgress));
		MySession.LoadingLocalAdd = (Action<float>)Delegate.Combine(MySession.LoadingLocalAdd, new Action<float>(AddLocalProgress));
		MySession.LoadingLocalClear = (Action)Delegate.Combine(MySession.LoadingLocalClear, new Action(ClearLocalProgress));
		MySession.LoadingLocalBoundSet = (Action<LoadingProgress, LoadingProgress>)Delegate.Combine(MySession.LoadingLocalBoundSet, new Action<LoadingProgress, LoadingProgress>(SetLocalBounds));
		MySession.LoadingLocalTotalSet = (Action<float>)Delegate.Combine(MySession.LoadingLocalTotalSet, new Action<float>(SetLocalTotal));
	}

	private void OnLocalRespawnRequested()
	{
		(MyMultiplayer.Static as MyMultiplayerClientBase).RequestBatchConfirmation();
		MyMultiplayer.Static.PendingReplicablesDone += MyMultiplayer_PendingReplicablesDone;
		MyMultiplayer.Static.LocalRespawnRequested -= OnLocalRespawnRequested;
		m_streamingTimeout = 0;
	}

	private void MyMultiplayer_PendingReplicablesDone()
	{
		m_isStreamed = true;
		if (MySession.Static.VoxelMaps.Instances.Count > 0)
		{
			MySandboxGame.AreClipmapsReady = false;
		}
		MyMultiplayer.Static.PendingReplicablesDone -= MyMultiplayer_PendingReplicablesDone;
	}

	public MyGuiScreenLoading(MyGuiScreenBase screenToLoad, MyGuiScreenGamePlay screenToUnload)
		: this(screenToLoad, screenToUnload, null)
	{
	}

	public override void RecreateControls(bool constructor)
	{
		base.RecreateControls(constructor);
		Vector2 vector = MyGuiManager.MeasureString(m_font, MyTexts.Get(MyCommonTexts.LoadingPleaseWaitUppercase), 1.1f);
		m_wheel = new MyGuiControlRotatingWheel(MyGuiConstants.LOADING_PLEASE_WAIT_POSITION - new Vector2(0f, 0.09f + vector.Y), MyGuiConstants.ROTATING_WHEEL_COLOR, 0.36f, MyGuiDrawAlignEnum.HORISONTAL_CENTER_AND_VERTICAL_CENTER, m_rotatingWheelTexture, manualRotationUpdate: false, MyPerGameSettings.GUI.MultipleSpinningWheels);
		m_multiTextControl = new MyGuiControlMultilineText(contents: string.IsNullOrEmpty(m_customTextFromConstructor) ? new StringBuilder(m_currentText.ToString()) : new StringBuilder(m_customTextFromConstructor), position: new Vector2(0.5f, 0.66f), size: new Vector2(0.9f, 0.2f), backgroundColor: Vector4.One, font: m_font, textScale: 1f, textAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_BOTTOM, drawScrollbarV: false, drawScrollbarH: false);
		m_multiTextControl.BorderEnabled = false;
		m_multiTextControl.OriginAlign = MyGuiDrawAlignEnum.HORISONTAL_CENTER_AND_VERTICAL_BOTTOM;
		m_multiTextControl.TextBoxAlign = MyGuiDrawAlignEnum.HORISONTAL_CENTER_AND_VERTICAL_BOTTOM;
		Controls.Add(m_wheel);
		CreateBadgeControl();
		RefreshText();
	}

	public override string GetFriendlyName()
	{
		return "MyGuiScreenLoading";
	}

	public override void LoadContent()
	{
		m_loadingTimeStart = new MyTimeSpan(Stopwatch.GetTimestamp());
		MySandboxGame.Log.WriteLine("MyGuiScreenLoading.LoadContent - START");
		MySandboxGame.Log.IncreaseIndent();
		m_isUltrawide = MyGuiManager.GetFullsceenAspectRatio() >= 2.3233333f;
		m_backgroundScreenTexture = m_backgroundTextureFromConstructor ?? GetRandomBackgroundTexture(m_isUltrawide);
		if (m_screenToUnload != null)
		{
			m_screenToUnload.IsLoaded = false;
			m_screenToUnload.CloseScreenNow();
		}
		base.LoadContent();
		MyRenderProxy.LimitMaxQueueSize = true;
		if (m_screenToLoad != null && !m_loadInDrawFinished && m_loadFinished)
		{
			m_screenToLoad.State = MyGuiScreenState.OPENING;
			m_screenToLoad.LoadContent();
		}
		else
		{
			m_loadFinished = false;
		}
		MySandboxGame.Log.DecreaseIndent();
		MySandboxGame.Log.WriteLine("MyGuiScreenLoading.LoadContent - END");
	}

	public static string GetRandomBackgroundTexture(bool getUltrawide = false)
	{
		string text = MyUtils.GetRandomInt(MyPerGameSettings.GUI.LoadingScreenIndexRange.X, MyPerGameSettings.GUI.LoadingScreenIndexRange.Y + 1).ToString().PadLeft(3, '0');
		if (getUltrawide)
		{
			return "Textures\\GUI\\Screens\\loading_background_ultrawide_" + text + ".dds";
		}
		return "Textures\\GUI\\Screens\\loading_background_" + text + ".dds";
	}

	public override void UnloadContent()
	{
		if (m_backgroundScreenTexture != null)
		{
			MyRenderProxy.UnloadTexture(m_backgroundScreenTexture);
		}
		if (m_backgroundTextureFromConstructor != null)
		{
			MyRenderProxy.UnloadTexture(m_backgroundTextureFromConstructor);
		}
		if (m_backgroundScreenTexture != null)
		{
			MyRenderProxy.UnloadTexture(m_rotatingWheelTexture);
		}
		if (m_screenToLoad != null && !m_loadFinished && m_loadInDrawFinished)
		{
			m_screenToLoad.UnloadContent();
			m_screenToLoad.UnloadData();
			m_screenToLoad = null;
		}
		if (m_screenToLoad != null && !m_loadInDrawFinished)
		{
			m_screenToLoad.UnloadContent();
		}
		MyRenderProxy.LimitMaxQueueSize = false;
		base.UnloadContent();
		Static = null;
	}

	public override bool Update(bool hasFocus)
	{
		if (!base.Update(hasFocus))
		{
			return false;
		}
		if (State == MyGuiScreenState.OPENED && !m_loadFinished)
		{
			m_loadFinished = true;
			MyHud.ScreenEffects.FadeScreen(0f);
			MyAudio.Static.Mute = true;
			MyAudio.Static.StopMusic();
			MyAudio.Static.ChangeGlobalVolume(0f, 0f);
			MyRenderProxy.DeferStateChanges(enabled: true);
			DrawLoading();
			if (m_screenToLoad != null)
			{
				MySandboxGame.Log.WriteLine("RunLoadingAction - START");
				RunLoad();
				MySession.LoadingStep?.Invoke(LoadingProgress.PROGRESS_STEP10);
				MySandboxGame.Log.WriteLine("RunLoadingAction - END");
			}
			if (m_screenToLoad != null)
			{
				MyScreenManager.AddScreenNow(m_screenToLoad);
				m_screenToLoad.Update(hasFocus: false);
			}
			m_screenToLoad = null;
			m_wheel.ManualRotationUpdate = true;
		}
		m_streamingTimeout++;
		bool flag = Sync.IsServer || Sandbox.Engine.Platform.Game.IsDedicated || MyMultiplayer.Static == null || !MyFakes.ENABLE_WAIT_UNTIL_MULTIPLAYER_READY || m_isStreamed || (MyFakes.LOADING_STREAMING_TIMEOUT_ENABLED && m_streamingTimeout >= STREAMING_TIMEOUT);
		if (m_runLoadEnded && m_loadFinished && (((MySandboxGame.IsGameReady & flag) && MySandboxGame.AreClipmapsReady) || m_exceptionDuringLoad) && !m_closed)
		{
			MyRenderProxy.DeferStateChanges(enabled: false);
			MyHud.ScreenEffects.FadeScreen(1f, (!MyFakes.TESTING_TOOL_PLUGIN) ? 5f : 0f);
			if (MyHud.ScreenEffects.IsBlackscreenFadeInProgress())
			{
				MyHudScreenEffects screenEffects = MyHud.ScreenEffects;
				screenEffects.OnBlackscreenFadeFinishedCallback = (Action)Delegate.Combine(screenEffects.OnBlackscreenFadeFinishedCallback, new Action(MyGameService.OnLoadingScreenCompleted));
			}
			else
			{
				MyGameService.OnLoadingScreenCompleted();
			}
			MyTimeSpan myTimeSpan = new MyTimeSpan(Stopwatch.GetTimestamp()) - m_loadingTimeStart;
			MySandboxGame.Log.WriteLine("Loading duration: " + myTimeSpan.Seconds);
			if (!m_exceptionDuringLoad && OnScreenLoadingFinished != null)
			{
				OnScreenLoadingFinished(myTimeSpan.Seconds);
				OnScreenLoadingFinished = null;
			}
			CloseScreenNow();
			DrawLoading();
			m_closed = true;
		}
		else if (m_loadFinished && !MySandboxGame.AreClipmapsReady && MySession.Static != null && MySession.Static.VoxelMaps.Instances.Count == 0)
		{
			MySandboxGame.AreClipmapsReady = true;
		}
		return true;
	}

	private void RunLoad()
	{
		m_exceptionDuringLoad = false;
		try
		{
			m_screenToLoad.RunLoadingAction();
		}
		catch (MyLoadingNeedXMLException ex)
		{
			m_exceptionDuringLoad = true;
			if (OnLoadingXMLAllowed != null)
			{
				UnloadOnException(exitToMainMenu: false);
				if (MySandboxGame.Static.SuppressLoadingDialogs)
				{
					OnLoadingXMLAllowed();
					return;
				}
				MyGuiSandbox.AddScreen(MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Error, MyMessageBoxButtonsType.OK, MyTexts.Get(MyCommonTexts.LoadingNeedsXML), MyTexts.Get(MyCommonTexts.MessageBoxCaptionInfo), null, null, null, null, delegate
				{
					OnLoadingXMLAllowed();
				}));
			}
			else
			{
				OnLoadException(ex, new StringBuilder(ex.Message), 1.5f);
			}
		}
		catch (MyLoadingException ex2)
		{
			OnLoadException(ex2, new StringBuilder(ex2.Message), 1.5f);
			m_exceptionDuringLoad = true;
		}
		catch (OutOfMemoryException)
		{
			throw;
		}
		catch (Exception e)
		{
			OnLoadException(e, MyTexts.Get(MyCommonTexts.WorldFileIsCorruptedAndCouldNotBeLoaded));
			m_exceptionDuringLoad = true;
		}
		finally
		{
			m_runLoadEnded = true;
		}
	}

	protected override void OnClosed()
	{
		MyRenderProxy.DeferStateChanges(enabled: false);
		base.OnClosed();
		MyInput.Static.EnableInput(enable: true);
		MyAudio.Static.Mute = false;
		MySession.LoadingStep = (Action<LoadingProgress>)Delegate.Remove(MySession.LoadingStep, new Action<LoadingProgress>(SetProgress));
		MySession.LoadingLocalAdd = (Action<float>)Delegate.Remove(MySession.LoadingLocalAdd, new Action<float>(AddLocalProgress));
		MySession.LoadingLocalClear = (Action)Delegate.Remove(MySession.LoadingLocalClear, new Action(ClearLocalProgress));
		MySession.LoadingLocalBoundSet = (Action<LoadingProgress, LoadingProgress>)Delegate.Remove(MySession.LoadingLocalBoundSet, new Action<LoadingProgress, LoadingProgress>(SetLocalBounds));
		MySession.LoadingLocalTotalSet = (Action<float>)Delegate.Remove(MySession.LoadingLocalTotalSet, new Action<float>(SetLocalTotal));
	}

	private void UnloadOnException(bool exitToMainMenu)
	{
		MyRenderProxy.DeferStateChanges(enabled: false);
		DrawLoading();
		m_screenToLoad = null;
		if (MyGuiScreenGamePlay.Static != null)
		{
			MyGuiScreenGamePlay.Static.UnloadData();
			MyGuiScreenGamePlay.Static.UnloadContent();
		}
		MySandboxGame.IsUpdateReady = true;
		MySandboxGame.AreClipmapsReady = true;
		MySandboxGame.RenderTasksFinished = true;
		if (exitToMainMenu)
		{
			MySandboxGame.Log.WriteLine("UnloadOnExceptionAndExitToMenu started");
			MySessionLoader.UnloadAndExitToMenu();
		}
		else
		{
			MySandboxGame.Log.WriteLine("UnloadOnException started");
			MySessionLoader.Unload();
		}
	}

	private void OnLoadException(Exception e, StringBuilder errorText, float heightMultiplier = 1f)
	{
		MySandboxGame.Log.WriteLine("ERROR: Loading screen failed");
		MySandboxGame.Log.WriteLine(e);
		UnloadOnException(exitToMainMenu: true);
		MyLoadingNeedDLCException exception;
		MyGuiScreenMessageBox myGuiScreenMessageBox;
		if ((exception = e as MyLoadingNeedDLCException) != null)
		{
			myGuiScreenMessageBox = MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Info, MyMessageBoxButtonsType.YES_NO, messageCaption: MyTexts.Get(MyCommonTexts.RequiresAnyDlc), messageText: new StringBuilder().AppendFormat(MyTexts.GetString(MyPlatformGameSettings.LocalizationKeys.ScenarioRequiresDlc), MyTexts.GetString(exception.RequiredDLC.DisplayName)), okButtonText: null, cancelButtonText: null, yesButtonText: null, noButtonText: null, callback: (MyGuiScreenMessageBox.ResultEnum result) =>
			{
				if (result == MyGuiScreenMessageBox.ResultEnum.YES)
				{
					MyGameService.OpenDlcInShop(exception.RequiredDLC.AppId);
				}
			});
		}
		else
		{
			myGuiScreenMessageBox = MyGuiSandbox.CreateMessageBox(MyMessageBoxStyleEnum.Error, MyMessageBoxButtonsType.OK, errorText, MyTexts.Get(MyCommonTexts.MessageBoxCaptionError));
			Vector2 value = myGuiScreenMessageBox.Size.Value;
			value.Y *= heightMultiplier;
			myGuiScreenMessageBox.Size = value;
			myGuiScreenMessageBox.RecreateControls(constructor: false);
		}
		MyGuiSandbox.AddScreen(myGuiScreenMessageBox);
	}

	public override void HandleInput(bool receivedFocusInThisUpdate)
	{
		base.HandleInput(receivedFocusInThisUpdate);
	}

	public void SetLocalBounds(LoadingProgress start, LoadingProgress end)
	{
		m_localProgressDelta = _progressMap[end] - _progressMap[start];
		m_localProgressMin = m_progress;
	}

	public void ClearLocalProgress()
	{
		m_localTotal = 1f;
		m_localProgress = 0f;
		m_localProgressDelta = 0f;
	}

	public void SetLocalTotal(float total)
	{
		m_localTotal = total;
		m_localProgress = 0f;
	}

	public void AddLocalProgress(float amount = 1f)
	{
		SetLocalProgress(m_localProgress + amount);
	}

	public void SetLocalProgress(float progress)
	{
		m_localProgress = progress;
		if (m_localTotal > 0f)
		{
			float num = MathHelper.Clamp(m_localProgress / m_localTotal, 0f, 1f);
			SetProgress(m_localProgressMin + num * m_localProgressDelta);
		}
	}

	public void SetProgress(LoadingProgress progress)
	{
		SetProgress(_progressMap[progress]);
	}

	private void SetProgress(float progress)
	{
		m_progress = progress;
		int num = (int)(m_progress * 100f);
		if (num != m_displayProgress)
		{
			m_displayProgress = num;
			if (MyUtils.MainThread == Thread.CurrentThread)
			{
				DrawLoading();
			}
		}
	}

	public bool DrawLoading()
	{
		DrawInternal();
		bool result = base.Draw();
		MyRenderProxy.AfterUpdate(null, gate: false);
		MyRenderProxy.BeforeUpdate();
		return result;
	}

	private void CreateBadgeControl()
	{
		Vector2 size = new Vector2(800f, 160f) / MyGuiConstants.GUI_OPTIMAL_SIZE;
		Vector2 position = MyGuiManager.ComputeFullscreenGuiCoordinate(MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_TOP, 44, 68) + new Vector2(0.005f, 0.19f) - GetPosition();
		m_badgeWall = new MyGuiControlDlcBadgeWall(position, size);
		MyGuiControlDlcBadgeWall badgeWall = m_badgeWall;
		badgeWall.OnClick = (Action<MyGuiControlDlcBadgeWall.MyBadge>)Delegate.Combine(badgeWall.OnClick, (Action<MyGuiControlDlcBadgeWall.MyBadge>)((MyGuiControlDlcBadgeWall.MyBadge m_badgeWall) =>
		{
			MyGameService.OpenDlcInShop(m_badgeWall.DLCId);
		}));
		m_badgeWall.OriginAlign = MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_TOP;
		Controls.Add(m_badgeWall);
	}

	private void DrawInternal()
	{
		Color color = new Color(255, 255, 255, 250);
		color.A = (byte)((float)(int)color.A * m_transitionAlpha);
		if (!m_backgroundRectangle.HasValue)
		{
			CalculateBackgroundRectangle();
		}
		MyGuiManager.DrawSpriteBatch(m_backgroundScreenTexture, m_backgroundRectangle.Value, new Color(new Vector4(1f, 1f, 1f, m_transitionAlpha)), ignoreBounds: true, waitTillLoaded: true);
		MyGuiManager.DrawSpriteBatch("Textures\\Gui\\Screens\\screen_background_fade.dds", m_backgroundRectangle.Value, new Color(new Vector4(1f, 1f, 1f, m_transitionAlpha)), ignoreBounds: true, waitTillLoaded: true);
		MyGuiSandbox.DrawGameLogoHandler(m_transitionAlpha, MyGuiManager.ComputeFullscreenGuiCoordinate(MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_TOP, 44, 68), new Vector2(0.005f, 0.19f));
		LastBackgroundTexture = m_backgroundScreenTexture;
		MyGuiManager.DrawString(m_font, MyTexts.GetString(MyCommonTexts.LoadingPleaseWaitUppercase), MyGuiConstants.LOADING_PLEASE_WAIT_POSITION, MyGuiSandbox.GetDefaultTextScaleWithLanguage() * 1.1f, new Color(MyGuiConstants.LOADING_PLEASE_WAIT_COLOR * m_transitionAlpha), MyGuiDrawAlignEnum.HORISONTAL_CENTER_AND_VERTICAL_BOTTOM);
		MyGuiManager.DrawString(m_font, $"{m_displayProgress}%", MyGuiConstants.LOADING_PERCENTAGE_POSITION, MyGuiSandbox.GetDefaultTextScaleWithLanguage() * 1.1f, new Color(MyGuiConstants.LOADING_PLEASE_WAIT_COLOR * m_transitionAlpha), MyGuiDrawAlignEnum.HORISONTAL_CENTER_AND_VERTICAL_BOTTOM);
		if (string.IsNullOrEmpty(m_customTextFromConstructor))
		{
			string font = m_font;
			Vector2 positionAbsoluteBottomLeft = m_multiTextControl.GetPositionAbsoluteBottomLeft();
			Vector2 textSize = m_multiTextControl.TextSize;
			MyGuiManager.DrawString(normalizedCoord: positionAbsoluteBottomLeft + new Vector2((m_multiTextControl.Size.X - textSize.X) * 0.5f + 0.025f, 0.025f), font: font, text: m_authorWithDash.ToString(), scale: MyGuiSandbox.GetDefaultTextScaleWithLanguage());
		}
		m_multiTextControl.Draw(1f, 1f);
	}

	private void CalculateBackgroundRectangle()
	{
		Rectangle fullscreenRectangle = MyGuiManager.GetFullscreenRectangle();
		Vector2I vector2I = (m_isUltrawide ? MyGuiConstants.LOADING_BACKGROUND_ULTRAWIDE_TEXTURE_REAL_SIZE : MyGuiConstants.LOADING_BACKGROUND_TEXTURE_REAL_SIZE);
		float fullsceenAspectRatio = MyGuiManager.GetFullsceenAspectRatio();
		float num = (float)vector2I.X / (float)vector2I.Y;
		Rectangle value = fullscreenRectangle;
		if (fullsceenAspectRatio > num)
		{
			float num2 = (float)fullscreenRectangle.Width / (float)vector2I.X;
			value.Y = -(int)((num2 * (float)vector2I.Y - (float)fullscreenRectangle.Height) / 2f);
			value.Height = (int)(num2 * (float)vector2I.Y);
			value.Width = fullscreenRectangle.Width;
		}
		else
		{
			float num3 = (float)fullscreenRectangle.Height / (float)vector2I.Y;
			value.X = -(int)((num3 * (float)vector2I.X - (float)fullscreenRectangle.Width) / 2f);
			value.Width = (int)(num3 * (float)vector2I.X);
			value.Height = fullscreenRectangle.Height;
		}
		m_backgroundRectangle = value;
	}

	public override bool Draw()
	{
		DrawInternal();
		return base.Draw();
	}

	private void RefreshText()
	{
		if (string.IsNullOrEmpty(m_customTextFromConstructor))
		{
			m_multiTextControl.TextEnum = MyStringId.GetOrCompute(m_currentText.ToString());
			if (m_currentText is MyLoadingScreenQuote)
			{
				m_authorWithDash.Clear().Append("- ").AppendStringBuilder(MyTexts.Get((m_currentText as MyLoadingScreenQuote).Author))
					.Append(" -");
			}
		}
	}

	public override void OnRemoved()
	{
		base.OnRemoved();
	}
}
