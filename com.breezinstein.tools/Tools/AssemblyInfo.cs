using System.Runtime.CompilerServices;

// The play-mode test assembly exercises the internal safe-area seam (SafeArea.SafeAreaProvider) so that notched
// layouts can be covered without a physically notched device.
[assembly: InternalsVisibleTo("BreezeTools.PlayTests")]
