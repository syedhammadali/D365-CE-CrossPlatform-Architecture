using System;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;


namespace Sha.CeFullStack.Plugins
{
    public class ValidateOpportunityWinPlugin : IPlugin
    {
        // Update to match your sha_creditstatus "Hold" integer value in Dataverse
        private const int CreditStatusHold = 100000001;

        public void Execute(IServiceProvider serviceProvider)
        {
            IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            IOrganizationServiceFactory serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            // The "Win" message on Opportunity passes the OpportunityClose entity in "OpportunityClose"
            if (!context.InputParameters.Contains("OpportunityClose") || !(context.InputParameters["OpportunityClose"] is Entity opportunityClose))
            {
                return;
            }

            if (!opportunityClose.Contains("opportunityid") || !(opportunityClose["opportunityid"] is EntityReference oppRef))
            {
                return;
            }

            // Retrieve Opportunity details
            Entity opportunity = service.Retrieve(
                "opportunity",
                oppRef.Id,
                new ColumnSet("name", "estimatedvalue", "parentaccountid", "sha_erpsyncapproved")
            );

            if (!opportunity.Contains("parentaccountid") || !(opportunity["parentaccountid"] is EntityReference accountRef))
            {
                return;
            }

            // Retrieve Parent Account Credit Status and Credit Limit
            Entity account = service.Retrieve(
                "account",
                accountRef.Id,
                new ColumnSet("name", "sha_creditstatus", "sha_creditlimit")
            );

            int? creditStatus = account.GetAttributeValue<OptionSetValue>("sha_creditstatus")?.Value;
            decimal creditLimit = account.GetAttributeValue<Money>("sha_creditlimit")?.Value ?? 0m;
            decimal estRevenue = opportunity.GetAttributeValue<Money>("estimatedvalue")?.Value ?? 0m;
            bool erpSyncApproved = opportunity.GetAttributeValue<bool>("sha_erpsyncapproved");
            string accountName = account.GetAttributeValue<string>("name") ?? "Parent Account";

            // 1. Block Win if Account is on ERP Credit Hold
            if (creditStatus == CreditStatusHold)
            {
                throw new InvalidPluginExecutionException(
                    $"Cannot close Opportunity as Won: {accountName} is currently on ERP Credit Hold."
                );
            }

            // 2. Block Win if Estimated Revenue exceeds Credit Limit without ERP Sync Approval
            if (creditLimit > 0m && estRevenue > creditLimit && !erpSyncApproved)
            {
                throw new InvalidPluginExecutionException(
                    $"Cannot close Opportunity as Won: Estimated Revenue ({estRevenue:N2}) exceeds {accountName}'s ERP Credit Limit ({creditLimit:N2}) without ERP Sync Approval."
                );
            }
        }
    }
}
