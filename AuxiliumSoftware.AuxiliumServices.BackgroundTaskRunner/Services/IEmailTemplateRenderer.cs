using System.Collections.Generic;

namespace AuxiliumSoftware.AuxiliumServices.TaskRunner.Services
{
    public interface IEmailTemplateRenderer
    {
        string Render(string templateName, string locale, Dictionary<string, string> data);
        string TranslateSubject(string subject, string locale);
    }
}
