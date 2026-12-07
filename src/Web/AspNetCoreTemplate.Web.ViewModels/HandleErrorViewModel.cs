namespace AspNetCoreTemplate.Web.ViewModels
{
    public class HandleErrorViewModel
    {
        public int ErrorCode { get; set; }

        public string Title => this.ErrorCode == 404 ? "Page not found" : "Error";

        public string Description =>
            this.ErrorCode == 404
                ? "Sorry, the page you are looking for does not exist."
                : "An error occurred while processing your request.";
    }
}
