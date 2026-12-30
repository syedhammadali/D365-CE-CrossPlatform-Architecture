using System;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace Sha.CeFullStack.Plugins
{
    public class OnWorkOrderCompletedPlugin : IPlugin
    {
        // Standard Dataverse Field Service System Status value for "Completed"
        private const int WorkOrderStatusCompleted = 690970003;

        public void Execute(IServiceProvider serviceProvider)
        {
            IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            IOrganizationServiceFactory serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            if (!context.InputParameters.Contains("Target") || !(context.InputParameters["Target"] is Entity target))
            {
                return;
            }

            // Check if msdyn_systemstatus was updated to Completed (690970003)
            if (!target.Contains("msdyn_systemstatus") || !(target["msdyn_systemstatus"] is OptionSetValue statusOption))
            {
                return;
            }

            if (statusOption.Value != WorkOrderStatusCompleted)
            {
                return;
            }

            // Retrieve the full Work Order to get the Primary Incident Customer Asset
            Entity workOrder = service.Retrieve(
                "msdyn_workorder",
                target.Id,
                new ColumnSet("msdyn_name", "msdyn_customerasset")
            );

            if (!workOrder.Contains("msdyn_customerasset") || !(workOrder["msdyn_customerasset"] is EntityReference assetRef))
            {
                return;
            }

            string workOrderNumber = workOrder.GetAttributeValue<string>("msdyn_name") ?? target.Id.ToString();

            // 1. Update Last Service Date on the Customer Asset
            Entity assetToUpdate = new Entity("msdyn_customerasset", assetRef.Id);
            assetToUpdate["sha_lastservicedate"] = DateTime.UtcNow;
            service.Update(assetToUpdate);

            // 2. Create a Service History Note on the Customer Asset Timeline
            Entity annotation = new Entity("annotation");
            annotation["subject"] = $"Work Order {workOrderNumber} Completed";
            annotation["notetext"] = $"Preventive maintenance / inspection completed on {DateTime.UtcNow:yyyy-MM-dd}. Asset Last Service Date synchronized.";
            annotation["objectid"] = assetRef;
            service.Create(annotation);
        }
    }
}
