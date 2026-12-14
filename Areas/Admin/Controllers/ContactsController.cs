using System.Web.Mvc;

namespace ShopTheThao.Areas.Admin.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ContactsController : Controller
    {
        // GET: Admin/Contacts
        public ActionResult Index()
        {
            return RedirectToAction("Index", "Reviews", new { area = "Admin", tab = "contacts" });
        }
    }
}
