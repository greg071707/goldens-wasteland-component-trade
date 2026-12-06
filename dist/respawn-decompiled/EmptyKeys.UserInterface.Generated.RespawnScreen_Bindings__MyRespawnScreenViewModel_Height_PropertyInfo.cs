using System;
using System.CodeDom.Compiler;
using EmptyKeys.UserInterface.Data;
using Sandbox.Game.Screens.ViewModels;

namespace EmptyKeys.UserInterface.Generated.RespawnScreen_Bindings;

[GeneratedCode("Empty Keys UI Generator", "3.2.0.0")]
public class MyRespawnScreenViewModel_Height_PropertyInfo : IPropertyInfo
{
	public Type PropertyType => typeof(float);

	public bool IsResolved => true;

	public object GetValue(object obj)
	{
		return ((MyRespawnScreenViewModel)obj).Height;
	}

	public object GetValue(object obj, object[] index)
	{
		return null;
	}

	public void SetValue(object obj, object value)
	{
		((MyRespawnScreenViewModel)obj).Height = (float)value;
	}

	public void SetValue(object obj, object value, object[] index)
	{
	}
}
