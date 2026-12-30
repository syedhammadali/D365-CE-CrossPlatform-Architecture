var Sha = Sha  {};
Sha.OpportunityForm = (function () {
    use strict;

     Update this integer to match your sha_creditstatus Hold choice value in Dataverse
    const CREDIT_STATUS = {
        APPROVED 100000000,
        HOLD 100000001,
        REVIEW_REQUIRED 100000002
    };

    const NOTIFICATION_IDS = {
        CREDIT_HOLD SHA_CREDIT_HOLD_ERROR,
        CREDIT_LIMIT SHA_CREDIT_LIMIT_WARNING
    };

    
      Main Form onLoad handler
     
    function onLoad(executionContext) {
        const formContext = executionContext.getFormContext();

         Register onChange events dynamically
        const customerAttr = formContext.getAttribute(parentaccountid);
        const estRevenueAttr = formContext.getAttribute(estimatedvalue);

        if (customerAttr) {
            customerAttr.addOnChange(validateAccountCredit);
        }
        if (estRevenueAttr) {
            estRevenueAttr.addOnChange(validateAccountCredit);
        }

         Run initial check on load
        validateAccountCredit(executionContext);
    }

    
      Queries parent Account credit status and limit via Xrm.WebApi
     
    async function validateAccountCredit(executionContext) {
        const formContext = executionContext.getFormContext();

         Clear any existing notifications first
        formContext.ui.clearFormNotification(NOTIFICATION_IDS.CREDIT_HOLD);
        formContext.ui.clearFormNotification(NOTIFICATION_IDS.CREDIT_LIMIT);

        const customerAttr = formContext.getAttribute(parentaccountid);
        const erpApprovedControl = formContext.getControl(sha_erpsyncapproved);

        if (!customerAttr  !customerAttr.getValue()  customerAttr.getValue().length === 0) {
            if (erpApprovedControl) {
                erpApprovedControl.setDisabled(false);
            }
            return;
        }

        const accountLookup = customerAttr.getValue()[0];
        const accountId = accountLookup.id.replace([{}]g, );
        const estRevenue = formContext.getAttribute(estimatedvalue).getValue()  0;

        try {
            const account = await Xrm.WebApi.retrieveRecord(
                account,
                accountId,
                $select=name,sha_creditstatus,sha_creditlimit
            );

            const creditStatus = account.sha_creditstatus;
            const creditLimit = account.sha_creditlimit  0;

             1. Check if Account is on ERP Credit Hold
            if (creditStatus === CREDIT_STATUS.HOLD) {
                formContext.ui.setFormNotification(
                    `ERP Credit Hold ${account.name} is currently on Credit Hold. Opportunity cannot be closed as Won.`,
                    ERROR,
                    NOTIFICATION_IDS.CREDIT_HOLD
                );

                 Reset and lock ERP Sync Approved field
                const erpApprovedAttr = formContext.getAttribute(sha_erpsyncapproved);
                if (erpApprovedAttr) {
                    erpApprovedAttr.setValue(false);
                }
                if (erpApprovedControl) {
                    erpApprovedControl.setDisabled(true);
                }
                return;
            } else if (erpApprovedControl) {
                erpApprovedControl.setDisabled(false);
            }

             2. Check if Estimated Revenue exceeds Account's Credit Limit
            if (creditLimit  0 && estRevenue  creditLimit) {
                formContext.ui.setFormNotification(
                    `Credit Limit Warning Estimated Revenue (${estRevenue}) exceeds ${account.name}'s ERP Credit Limit (${creditLimit}). ERP Sync Approval is required before winning.`,
                    WARNING,
                    NOTIFICATION_IDS.CREDIT_LIMIT
                );
            }
        } catch (error) {
            console.error(Sha.OpportunityForm.validateAccountCredit error, error.message);
        }
    }

    return {
        onLoad onLoad
    };
})();
