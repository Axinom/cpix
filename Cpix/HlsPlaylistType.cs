namespace Axinom.Cpix
{
	/// <summary>
	/// Values of the HLSSignalingData playlist attribute. CPIX 2.4 renamed the HLS "master"
	/// playlist to "multiVariant", following the HLS specification.
	/// </summary>
	public sealed class HlsPlaylistType
	{
		public const string MultiVariant = "multiVariant";
		public const string Media = "media";
	}
}