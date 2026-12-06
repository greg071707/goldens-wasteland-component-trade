using System.CodeDom.Compiler;
using EmptyKeys.UserInterface.Controls;
using EmptyKeys.UserInterface.Data;
using EmptyKeys.UserInterface.Generated.RespawnScreen_Bindings;
using EmptyKeys.UserInterface.Media;
using EmptyKeys.UserInterface.Media.Imaging;
using EmptyKeys.UserInterface.Themes;
using Sandbox.Game.Screens.ViewModels;

namespace EmptyKeys.UserInterface.Generated;

[GeneratedCode("Empty Keys UI Generator", "3.2.0.0")]
public class RespawnScreen : UIRoot
{
	private Grid rootGrid;

	private Image e_0;

	private Grid e_1;

	private ImageButton e_2;

	private StackPanel e_3;

	private TextBlock e_4;

	private Border e_5;

	public RespawnScreen()
	{
		Initialize();
	}

	public RespawnScreen(int width, int height)
		: base(width, height)
	{
		Initialize();
	}

	private void Initialize()
	{
		Style style = RootStyle.CreateRootStyle();
		style.TargetType = GetType();
		Style = style;
		InitializeComponent();
	}

	private void InitializeComponent()
	{
		Background = new SolidColorBrush(new ColorW(255, 255, 255, 0));
		MessageBoxOverlay = new ColorW(0, 0, 0, 240);
		InitializeElementResources(this);
		rootGrid = new Grid();
		Content = rootGrid;
		rootGrid.Name = "rootGrid";
		rootGrid.HorizontalAlignment = HorizontalAlignment.Center;
		rootGrid.VerticalAlignment = VerticalAlignment.Center;
		RowDefinition rowDefinition = new RowDefinition();
		rowDefinition.Height = new GridLength(0.1f, GridUnitType.Star);
		rootGrid.RowDefinitions.Add(rowDefinition);
		RowDefinition item = new RowDefinition();
		rootGrid.RowDefinitions.Add(item);
		RowDefinition rowDefinition2 = new RowDefinition();
		rowDefinition2.Height = new GridLength(0.1f, GridUnitType.Star);
		rootGrid.RowDefinitions.Add(rowDefinition2);
		Binding binding = new Binding("Width");
		binding.UseGeneratedBindings = true;
		rootGrid.SetBinding(UIElement.WidthProperty, binding);
		Binding binding2 = new Binding("Height");
		binding2.UseGeneratedBindings = true;
		rootGrid.SetBinding(UIElement.HeightProperty, binding2);
		e_0 = new Image();
		rootGrid.Children.Add(e_0);
		e_0.Name = "e_0";
		BitmapImage bitmapImage = new BitmapImage();
		bitmapImage.TextureAsset = "Textures\\GUI\\Screens\\screen_background.dds";
		e_0.Source = bitmapImage;
		e_0.Stretch = Stretch.Fill;
		Grid.SetRow(e_0, 1);
		Binding binding3 = new Binding("BackgroundOverlay");
		binding3.UseGeneratedBindings = true;
		e_0.SetBinding(ImageBrush.ColorOverlayProperty, binding3);
		e_1 = new Grid();
		rootGrid.Children.Add(e_1);
		e_1.Name = "e_1";
		RowDefinition rowDefinition3 = new RowDefinition();
		rowDefinition3.Height = new GridLength(1f, GridUnitType.Auto);
		e_1.RowDefinitions.Add(rowDefinition3);
		RowDefinition rowDefinition4 = new RowDefinition();
		rowDefinition4.Height = new GridLength(1f, GridUnitType.Auto);
		e_1.RowDefinitions.Add(rowDefinition4);
		RowDefinition rowDefinition5 = new RowDefinition();
		rowDefinition5.Height = new GridLength(1f, GridUnitType.Auto);
		e_1.RowDefinitions.Add(rowDefinition5);
		RowDefinition rowDefinition6 = new RowDefinition();
		rowDefinition6.Height = new GridLength(1f, GridUnitType.Auto);
		e_1.RowDefinitions.Add(rowDefinition6);
		RowDefinition item2 = new RowDefinition();
		e_1.RowDefinitions.Add(item2);
		RowDefinition rowDefinition7 = new RowDefinition();
		rowDefinition7.Height = new GridLength(1f, GridUnitType.Auto);
		e_1.RowDefinitions.Add(rowDefinition7);
		RowDefinition rowDefinition8 = new RowDefinition();
		rowDefinition8.Height = new GridLength(1f, GridUnitType.Auto);
		e_1.RowDefinitions.Add(rowDefinition8);
		RowDefinition rowDefinition9 = new RowDefinition();
		rowDefinition9.Height = new GridLength(1f, GridUnitType.Auto);
		e_1.RowDefinitions.Add(rowDefinition9);
		RowDefinition rowDefinition10 = new RowDefinition();
		rowDefinition10.Height = new GridLength(1f, GridUnitType.Auto);
		e_1.RowDefinitions.Add(rowDefinition10);
		RowDefinition rowDefinition11 = new RowDefinition();
		rowDefinition11.Height = new GridLength(10f, GridUnitType.Pixel);
		e_1.RowDefinitions.Add(rowDefinition11);
		ColumnDefinition columnDefinition = new ColumnDefinition();
		columnDefinition.Width = new GridLength(75f, GridUnitType.Pixel);
		e_1.ColumnDefinitions.Add(columnDefinition);
		ColumnDefinition columnDefinition2 = new ColumnDefinition();
		columnDefinition2.Width = new GridLength(4f, GridUnitType.Star);
		e_1.ColumnDefinitions.Add(columnDefinition2);
		ColumnDefinition columnDefinition3 = new ColumnDefinition();
		columnDefinition3.Width = new GridLength(75f, GridUnitType.Pixel);
		e_1.ColumnDefinitions.Add(columnDefinition3);
		Grid.SetRow(e_1, 1);
		e_2 = new ImageButton();
		e_1.Children.Add(e_2);
		e_2.Name = "e_2";
		e_2.Height = 24f;
		e_2.Width = 24f;
		e_2.Margin = new Thickness(16f, 16f, 16f, 16f);
		e_2.HorizontalAlignment = HorizontalAlignment.Right;
		e_2.VerticalAlignment = VerticalAlignment.Center;
		e_2.ImageStretch = Stretch.Uniform;
		BitmapImage bitmapImage2 = new BitmapImage();
		bitmapImage2.TextureAsset = "Textures\\GUI\\Controls\\button_close_symbol.dds";
		e_2.ImageNormal = bitmapImage2;
		BitmapImage bitmapImage3 = new BitmapImage();
		bitmapImage3.TextureAsset = "Textures\\GUI\\Controls\\button_close_symbol_highlight.dds";
		e_2.ImageHover = bitmapImage3;
		BitmapImage bitmapImage4 = new BitmapImage();
		bitmapImage4.TextureAsset = "Textures\\GUI\\Controls\\button_close_symbol_highlight.dds";
		e_2.ImagePressed = bitmapImage4;
		Grid.SetColumn(e_2, 2);
		Binding binding4 = new Binding("CloseScreenCommand");
		binding4.UseGeneratedBindings = true;
		e_2.SetBinding(Button.CommandProperty, binding4);
		e_3 = new StackPanel();
		e_1.Children.Add(e_3);
		e_3.Name = "e_3";
		Grid.SetColumn(e_3, 1);
		Grid.SetRow(e_3, 1);
		e_4 = new TextBlock();
		e_3.Children.Add(e_4);
		e_4.Name = "e_4";
		e_4.HorizontalAlignment = HorizontalAlignment.Center;
		e_4.Foreground = new SolidColorBrush(new ColorW(255, 255, 255, 255));
		e_4.Text = "test";
		e_5 = new Border();
		e_3.Children.Add(e_5);
		e_5.Name = "e_5";
		e_5.Height = 2f;
		e_5.Margin = new Thickness(0f, 10f, 0f, 10f);
		e_5.Background = new SolidColorBrush(new ColorW(77, 99, 113, 255));
		ImageManager.Instance.AddImage("Textures\\GUI\\Screens\\screen_background.dds");
		ImageManager.Instance.AddImage("Textures\\GUI\\Controls\\button_close_symbol.dds");
		ImageManager.Instance.AddImage("Textures\\GUI\\Controls\\button_close_symbol_highlight.dds");
		GeneratedPropertyInfo.RegisterGeneratedProperty(typeof(MyRespawnScreenViewModel), "Width", typeof(MyRespawnScreenViewModel_Width_PropertyInfo));
		GeneratedPropertyInfo.RegisterGeneratedProperty(typeof(MyRespawnScreenViewModel), "Height", typeof(MyRespawnScreenViewModel_Height_PropertyInfo));
		GeneratedPropertyInfo.RegisterGeneratedProperty(typeof(MyRespawnScreenViewModel), "BackgroundOverlay", typeof(MyRespawnScreenViewModel_BackgroundOverlay_PropertyInfo));
		GeneratedPropertyInfo.RegisterGeneratedProperty(typeof(MyRespawnScreenViewModel), "CloseScreenCommand", typeof(MyRespawnScreenViewModel_CloseScreenCommand_PropertyInfo));
	}

	private static void InitializeElementResources(UIElement elem)
	{
		elem.Resources.MergedDictionaries.Add(Styles.Instance);
	}
}
