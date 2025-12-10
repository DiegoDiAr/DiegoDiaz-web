using DIMStudio.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;

namespace DIMStudio.Pages
{
    public class ContactoModel : PageModel
    {
        private readonly SmtpEmailSender _emailSender;
        private readonly ILogger<ContactoModel> _logger;

        public ContactoModel(SmtpEmailSender emailSender, ILogger<ContactoModel> logger)
        {
            _emailSender = emailSender;
            _logger = logger;
        }

        [BindProperty]
        public string Nombre { get; set; } = string.Empty;

        [BindProperty]
        public string Email { get; set; } = string.Empty;

        [BindProperty]
        public string Mensaje { get; set; } = string.Empty;

        public IActionResult OnGet()
        {
            // Si alguien entra directo a /Contacto lo mandamos al inicio
            return RedirectToPage("/Index");
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return RedirectToPage("/Index");
            }

            try
            {
                await _emailSender.SendContactAsync(Nombre, Email, Mensaje);
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex, "Error enviando correo de contacto");
                // Si falla, igual redirigimos al inicio (luego ves los logs)
            }

            return RedirectToPage("/Index");
        }
    }
}
