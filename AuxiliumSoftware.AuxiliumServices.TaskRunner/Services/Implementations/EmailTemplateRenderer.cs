using AuxiliumSoftware.AuxiliumServices.TaskRunner.Services;
using Microsoft.Extensions.Logging;
using Scriban;
using Scriban.Runtime;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text.Json;

namespace AuxiliumSoftware.AuxiliumServices.TaskRunner.Services.Implementations
{
    public class EmailTemplateRenderer : IEmailTemplateRenderer
    {
        private const string StylesTemplateName = "_Styles";
        private const string LayoutTemplateName = "_Layout";

        private readonly ILogger<EmailTemplateRenderer> _logger;
        private readonly Assembly _assembly;
        private readonly string _assemblyName;
        private readonly Dictionary<string, Dictionary<string, string>> _translations;

        public EmailTemplateRenderer(
            ILogger<EmailTemplateRenderer> logger
        )
        {
            _logger = logger;
            _assembly = Assembly.GetExecutingAssembly();
            _assemblyName = _assembly.GetName().Name!;
            _translations = LoadTranslations();
        }

        public string Render(string templateName, string locale, Dictionary<string, string> data)
        {
            var globals = new ScriptObject();

            globals.Import("t", new Func<string, string>(key => Translate(key, locale)));

            foreach (var (key, value) in data)
            {
                globals.Add(key, WebUtility.HtmlEncode(value));
            }

            globals.Add("locale", locale);

            if (RenderPart(StylesTemplateName, globals) == null)
            {
                _logger.LogWarning("Shared email styles '{Name}' not found, emails will be unstyled", StylesTemplateName);
            }

            var body = RenderPart(templateName, globals);
            if (body == null)
            {
                _logger.LogWarning("Template '{Name}' not found as embedded resource '{Resource}'",
                    templateName, ResourceNameFor(templateName));
                return $"<p>{WebUtility.HtmlEncode(data.GetValueOrDefault("body", ""))}</p>";
            }

            globals.SetValue("body", body, true);

            var document = RenderPart(LayoutTemplateName, globals);
            if (document == null)
            {
                _logger.LogWarning("Email layout '{Name}' not found, sending '{Template}' without it", LayoutTemplateName, templateName);
                return body;
            }

            return document;
        }

        public string TranslateSubject(string subject, string locale)
        {
            return Translate(subject, locale);
        }

        private string? RenderPart(string templateName, ScriptObject globals)
        {
            var templateText = ReadResource(ResourceNameFor(templateName));
            if (templateText == null)
            {
                return null;
            }

            var template = Template.Parse(templateText);

            if (template.HasErrors)
            {
                _logger.LogError("Template parse errors in '{Name}': {Errors}",
                    templateName, string.Join("; ", template.Messages));
                throw new InvalidOperationException($"Template '{templateName}' has parse errors");
            }

            var context = new TemplateContext();
            context.PushGlobal(globals);

            return template.Render(context);
        }

        private string ResourceNameFor(string templateName)
        {
            return $"{_assemblyName}.Templates.Emails.{templateName}.html";
        }

        private string Translate(string key, string locale)
        {
            if (_translations.TryGetValue(key, out var locales)
                && locales.TryGetValue(locale, out var translated)
                && !string.IsNullOrEmpty(translated))
            {
                return translated;
            }

            return key;
        }

        private Dictionary<string, Dictionary<string, string>> LoadTranslations()
        {
            var resourceName = $"{_assemblyName}.Translations.json";
            var json = ReadResource(resourceName);

            if (json == null)
            {
                _logger.LogError("Translations resource '{Resource}' not found", resourceName);
                return new Dictionary<string, Dictionary<string, string>>();
            }

            return JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(json)
                ?? new Dictionary<string, Dictionary<string, string>>();
        }

        private string? ReadResource(string resourceName)
        {
            using var stream = _assembly.GetManifestResourceStream(resourceName);
            if (stream == null) return null;

            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
    }
}
