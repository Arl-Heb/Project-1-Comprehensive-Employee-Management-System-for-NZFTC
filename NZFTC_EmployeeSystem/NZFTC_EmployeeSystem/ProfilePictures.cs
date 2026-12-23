using System;
using System.IO;
using System.Windows.Media.Imaging;
using NZFTC_EmployeeSystem.Data;

namespace NZFTC_EmployeeSystem
{
    /// <summary>Opens the picture someone picked or uploaded on their Account page.</summary>
    public static class ProfilePictures
    {
        /// <summary>The picture, or null when there isn't one that can be opened.</summary>
        public static BitmapImage? Load(string? savedPath, int width)
        {
            if (string.IsNullOrEmpty(savedPath))
                return null;

            // Preset avatars are saved as avatar_bee.png and live inside the app
            var source = savedPath.StartsWith("avatar_")
                ? new Uri($"pack://application:,,,/Images/{savedPath.Replace("avatar_", "")}")
                : new Uri(Path.Combine(AppDbContext.DataFolder, "ProfilePictures", savedPath));

            try
            {
                var picture = new BitmapImage();
                picture.BeginInit();
                picture.CacheOption = BitmapCacheOption.OnLoad;
                picture.DecodePixelWidth = width;
                picture.UriSource = source;
                picture.EndInit();
                picture.Freeze();
                return picture;
            }
            catch (Exception ex)
            {
                // A missing or damaged file just means initials are shown
                System.Diagnostics.Debug.WriteLine($"Could not open picture {savedPath}: {ex.Message}");
                return null;
            }
        }
    }
}
