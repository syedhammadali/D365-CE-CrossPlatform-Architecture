using System;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace Sha.CeFullStack.Plugins
{
    public class OnCaseClosePlugin : IPlugin
    {
        public void Execute(IServiceProvider serviceProvider)
        {
            IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            IOrganizationServiceFactory serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            // The "Close" message on Case (incident) passes IncidentResolution in "IncidentResolution"
            if (!context.InputParameters.Contains("IncidentResolution") || !(context.InputParameters["IncidentResolution"] is Entity incidentResolution))
            {
                return;
            }

            if (!incidentResolution.Contains("incidentid") || !(incidentResolution["incidentid"] is EntityReference caseRef))
            {
                return;
            }

            // Retrieve Case details
            Entity incident = service.Retrieve(
                "incident",
                caseRef.Id,
                new ColumnSet("title", "ticketnumber", "customerid")
            );

            string caseTitle = incident.GetAttributeValue<string>("title") ?? "Support Case";
            string ticketNumber = incident.GetAttributeValue<string>("ticketnumber") ?? "";

            // 1. Update Last Support Date on Parent Account (if Customer is an Account)
            if (incident.Contains("customerid") && incident["customerid"] is EntityReference customerRef && customerRef.LogicalName == "account")
            {
                Entity accountToUpdate = new Entity("account", customerRef.Id);
                accountToUpdate["sha_lastsupportdate"] = DateTime.UtcNow;
                service.Update(accountToUpdate);
            }

            // 2. Create a CSAT Follow-Up Task linked to the resolved Case
            Entity followUpTask = new Entity("task");
            followUpTask["subject"] = $"CSAT Follow-Up: {ticketNumber} - {caseTitle}";
            followUpTask["description"] = "Case resolved. Contact customer within 48 hours to verify resolution satisfaction.";
            followUpTask["regardingobjectid"] = caseRef;
            followUpTask["scheduledend"] = DateTime.UtcNow.AddDays(2);
            service.Create(followUpTask);
        }
    }
}
