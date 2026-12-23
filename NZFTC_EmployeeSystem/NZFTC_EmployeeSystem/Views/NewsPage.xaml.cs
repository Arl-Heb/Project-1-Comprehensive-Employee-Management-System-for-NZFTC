using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using NZFTC_EmployeeSystem.Data;
using NZFTC_EmployeeSystem.Models;

namespace NZFTC_EmployeeSystem.Views
{
    /// <summary>Company news. Everyone can read it, and admins can write, edit, pin and delete posts.</summary>
    public partial class NewsPage : Page
    {
        private readonly User _currentUser;
        private int? _editingId; // The post being edited, or null when writing a new one

        public NewsPage(User currentUser)
        {
            InitializeComponent();
            _currentUser = currentUser;
            WritePanel.Visibility = IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            LoadPosts();
        }

        private bool IsAdmin => _currentUser.Role == "Admin";

        private void LoadPosts()
        {
            try
            {
                using (var db = new AppDbContext())
                {
                    var posts = db.NewsPosts
                        .Include(n => n.PostedByUser!.Employee)
                        .OrderByDescending(n => n.IsPinned).ThenByDescending(n => n.PostedDate)
                        .ToList()
                        .Select(n => new PostRow(n.Id, n.Title, n.Body, n.IsPinned, IsAdmin, Byline(n)))
                        .ToList();

                    PostList.ItemsSource = posts;
                    NoNewsText.Visibility = posts.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                }
            }
            catch (Exception ex)
            {
                ShowError("loading the news", ex);
            }
        }

        private static string Byline(NewsPost post)
        {
            string date = post.PostedDate.ToString("d MMMM yyyy");
            string? writer = post.PostedByUser?.Employee?.FullName ?? post.PostedByUser?.Username;
            return writer == null ? date : $"{writer}, {date}";
        }

        private void Post_Click(object sender, RoutedEventArgs e)
        {
            string title = TitleTextBox.Text.Trim();
            string body = BodyTextBox.Text.Trim();

            if (title.Length == 0 || body.Length == 0)
            {
                MessageBox.Show(
                    "Please give the post a title and write something in it.",
                    "Missing Information",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var db = new AppDbContext())
                {
                    var post = _editingId == null ? null : db.NewsPosts.Find(_editingId);
                    if (post == null)
                    {
                        post = new NewsPost { PostedDate = DateTime.Now, PostedByUserId = _currentUser.Id };
                        db.NewsPosts.Add(post);
                    }

                    post.Title = title;
                    post.Body = body;
                    post.IsPinned = PinCheckBox.IsChecked == true;
                    db.SaveChanges();
                }

                StartNewPost();
                LoadPosts();
            }
            catch (Exception ex)
            {
                ShowError("saving the post", ex);
            }
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { DataContext: PostRow post })
                return;

            _editingId = post.Id;
            TitleTextBox.Text = post.Title;
            BodyTextBox.Text = post.Body;
            PinCheckBox.IsChecked = post.IsPinned;

            WriteTitle.Text = "Edit this post";
            PostButton.Content = "Save changes";
            CancelButton.Visibility = Visibility.Visible;
            TitleTextBox.Focus();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => StartNewPost();

        private void StartNewPost()
        {
            _editingId = null;
            TitleTextBox.Clear();
            BodyTextBox.Clear();
            PinCheckBox.IsChecked = false;

            WriteTitle.Text = "Write a post";
            PostButton.Content = "Post";
            CancelButton.Visibility = Visibility.Collapsed;
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { DataContext: PostRow row })
                return;

            var answer = MessageBox.Show(
                $"Delete \"{row.Title}\"?\n\nThis action cannot be undone.",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            if (answer != MessageBoxResult.Yes)
                return;

            try
            {
                using (var db = new AppDbContext())
                {
                    var post = db.NewsPosts.Find(row.Id);
                    if (post != null)
                    {
                        db.NewsPosts.Remove(post);
                        db.SaveChanges();
                    }
                }

                if (_editingId == row.Id)
                    StartNewPost();
                LoadPosts();
            }
            catch (Exception ex)
            {
                ShowError("deleting the post", ex);
            }
        }

        private static void ShowError(string doing, Exception ex) =>
            MessageBox.Show($"Error {doing}: {ErrorLog.Write(ex)}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);

        private void HelpButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "Reading:\n" +
                "- Pinned posts stay at the top, then the newest come first\n" +
                "- The bell at the top of the window lights up when there is a new post" +
                (IsAdmin
                    ? "\n\nWriting:\n" +
                      "- Fill in the title and the news, then click 'Post'\n" +
                      "- Everyone gets told about a new post, but not about edits\n" +
                      "- 'Keep it at the top' pins the post until you edit it and take the tick off"
                    : ""),
                "News Help",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        public record PostRow(int Id, string Title, string Body, bool IsPinned, bool CanEdit, string Byline);
    }
}
