namespace Aika.Host.Core.Exceptions;

public class PluginLoadFailedException : Exception
{
    public PluginLoadFailedException(string message) : base(message) { }
    public PluginLoadFailedException() : base() { }
}
