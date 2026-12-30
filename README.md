End-to-End Dynamics 365 CE & ERP Governance Suite

Full-Stack Architecture Showcase: Dynamics 365 Sales, Customer Service, Field Service & Power Pages

Architecture Overview

This repository demonstrates an enterprise cross-platform governance and customer lifecycle architecture bridging Dynamics 365 Customer Engagement (CE), Power Platform, and ERP (Finance & Operations) credit, service, and field maintenance workflows.
Show Code
Download diagram SVG

Core Modules & Technical Implementation


1. Sales & ERP Credit Governance

• Files: Plugins/ValidateOpportunityWinPlugin.cs, WebResources/opportunityForm.js
• Client-Side Validation (Xrm.WebApi): Real-time form notifications alerting account executives when an Opportunity's estimated revenue exceeds the parent Account's ERP credit limit (sha_creditlimit) or when the Account is placed on Credit Hold (sha_creditstatus).
• Server-Side Enforcement (PreOperation C# Plugin): Synchronous plugin registered on the specialized Win message of opportunity (OpportunityClose) to block deal closure if ERP credit thresholds or sha_erpsyncapproved checks fail.
• Deal Team Collaboration & ERP Handshake: Dynamic record sharing via Access Team Templates (Enterprise Deal Team) and an automated Power Automate cloud flow (statecode eq 1) generating a structured ERP sales order handshake payload.

2. Customer Service & SLA Escalation

• Files: Plugins/OnCaseClosePlugin.cs, WebResources/caseForm.js
• Entitlement Quota Management: Client-side Xrm.WebApi check displaying real-time warning/error banners when linked Entitlement remaining terms drop to <= 1.
• Post-Resolution Automation (PostOperation C# Plugin): Registered on Close of incident (IncidentResolution) to synchronize sha_lastsupportdate on the parent Account and schedule a 48-hour CSAT follow-up task.
• SLA Escalation & Queue Routing: Automated SLA KPI warning flow (Nearing Noncompliance) elevating Case priority to High and routing tickets into an Owner-Team-backed Queue (Tier 2 ERP Escalations).

3. Field Service & Asset Security

• Files: Plugins/OnWorkOrderCompletedPlugin.cs
• Universal Resource Scheduling (URS): End-to-end Customer Asset, Incident Type, Work Order, and Bookable Resource Booking scheduling workflow on the Schedule Board.
• Column-Level Security: Masked sensitive asset replacement costs (sha_replacementcost) using Dataverse Column Security Profiles (Field Technician Restricted Profile).
• Asset Lifecycle Sync (PostOperation C# Plugin): Filtered Update plugin on msdyn_workorder (msdyn_systemstatus) automatically updating sha_lastservicedate and logging maintenance notes on the parent msdyn_customerasset.

4. External Customer Portal (Power Pages)

• Files: PowerPages/MyAssetsAndSupport.html
• Zero-Trust Portal Security: Authenticated Users Web Roles paired with Account-scoped Table Permissions (incident and msdyn_customerasset) and bidirectional Append/Append To association rules.
• Liquid/FetchXML & Portal Web API: Dynamic Customer Asset status dashboard rendered via server-side Liquid FetchXML and authenticated Support Case creation via POST /_api/incidents with __RequestVerificationToken anti-forgery validation.

Repository Structure

Show Code
Download diagram SVG

Solution Deployment (ALM)

1. Import Solutions/CEFullStackLearning_1_0_0_1.zip into a Dataverse environment with Dynamics 365 Sales, Customer Service, and Field Service installed.
2. Register the compiled plugin assembly using the Power Platform CLI (pac tool prt) or Plugin Registration Tool if importing unmanaged components.
3. Configure Power Pages Site Settings (Webapi/incident/enabled = true, Webapi/incident/fields = *) and assign Account-scoped Table Permissions to the Authenticated Users Web Role.