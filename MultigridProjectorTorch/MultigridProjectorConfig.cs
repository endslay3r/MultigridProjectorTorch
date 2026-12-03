using System;
using System.IO;
using Torch;
using Torch.Views;

namespace MultigridProjectorServer
{
    [Serializable]
    public class MultigridProjectorConfig : ViewModel
    {
        private const string ConfigFileName = "MultigridProjector.cfg";
        public static string ConfigFilePath => Path.Combine(MultigridProjectorPlugin.Instance.StoragePath, ConfigFileName);

        private bool setPreviewBlockVisuals;

        [Display(Order = 1, GroupName = "Compatibility", Name = "Set preview block visuals", Description = "Compatibility with mods depending on preview block transparency.")]
        public bool SetPreviewBlockVisuals
        {
            get => setPreviewBlockVisuals;
            set
            {
                setPreviewBlockVisuals = value;
                OnPropertyChanged();
            }
        }

        private bool allowProjectionInVoxels = true;

        [Display(Order = 2, GroupName = "Compatibility", Name = "Allow welding projections in voxels", Description = "Allow projected blocks that touch or intersect voxel terrain to be welded. Matches the client hologram display and vanilla projector behavior. Disable to restore the stricter upstream behavior.")]
        public bool AllowProjectionInVoxels
        {
            get => allowProjectionInVoxels;
            set
            {
                allowProjectionInVoxels = value;
                OnPropertyChanged();
            }
        }

        private int _projectionPcuLimitPercent;

        [Display(Description = "Limit on the PCU of the projections a player may load, in percent of the player's PCU limit. 0 turns it off.", Name = "Projection PCU limit percent", Order = 3, GroupName = "Compatibility")]
        public int ProjectionPcuLimitPercent
        {
            get => _projectionPcuLimitPercent;
            set
            {
                _projectionPcuLimitPercent = value;
                OnPropertyChanged(nameof(ProjectionPcuLimitPercent));
            }
        }
    }
}