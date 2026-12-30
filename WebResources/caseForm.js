var Sha = Sha || {};
Sha.CaseForm = (function () {
    "use strict";

    const NOTIFICATION_ID = "SHA_ENTITLEMENT_QUOTA_WARNING";

    function onLoad(executionContext) {
        const formContext = executionContext.getFormContext();
        const entitlementAttr = formContext.getAttribute("entitlementid");

        if (entitlementAttr) {
            entitlementAttr.addOnChange(checkEntitlementQuota);
        }

        checkEntitlementQuota(executionContext);
    }

    async function checkEntitlementQuota(executionContext) {
        const formContext = executionContext.getFormContext();
        formContext.ui.clearFormNotification(NOTIFICATION_ID);

        const entitlementAttr = formContext.getAttribute("entitlementid");
        if (!entitlementAttr || !entitlementAttr.getValue() || entitlementAttr.getValue().length === 0) {
            return;
        }

        const entitlementId = entitlementAttr.getValue()[0].id.replace(/[{}]/g, "");

        try {
            const entitlement = await Xrm.WebApi.retrieveRecord(
                "entitlement",
                entitlementId,
                "?$select=name,remainingterms,totalterms"
            );

            const remaining = entitlement.remainingterms ?? 0;
            const total = entitlement.totalterms ?? 0;

            if (remaining <= 1) {
                formContext.ui.setFormNotification(
                    `Low Support Quota: "${entitlement.name}" only has ${remaining} of ${total} cases remaining. Notify Account Manager for renewal.`,
                    remaining === 0 ? "ERROR" : "WARNING",
                    NOTIFICATION_ID
                );
            }
        } catch (error) {
            console.error("Sha.CaseForm.checkEntitlementQuota error:", error.message);
        }
    }

    return {
        onLoad: onLoad
    };
})();
