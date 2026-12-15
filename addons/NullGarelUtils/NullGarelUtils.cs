#if TOOLS
using Godot;
using NullGarel.Util.Log;
using System;

[Tool]
public partial class NullGarelUtils : EditorPlugin
{
	public override void _EnterTree()
	{
		NcLogger.Log("NullGarel.Util addon v1.0 initialized", NcLogger.LogType.Info);
	}

}
#endif
