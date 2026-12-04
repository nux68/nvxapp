# Basic functions manual
Access, menu, users, companies, registries and support

## Introduction
This manual describes the functions shared by the whole application. It is built on **your menu**: one chapter for each section you see and one paragraph for each item, with a screenshot of the page. The applications active for your company (attendance, CRM, document management) each have their own manual, downloadable from the **Support** section.

The application is organised on several levels:
- **Dealer**: manages the financial advisors and activates the applications;
- **Financial advisor**: follows the companies;
- **Company**: its administrators and employees use the active applications.

### The menu
The side menu is divided into expandable sections: **Access**, **Administration**, one section for each active application and **Support**. After logging in, the first available application opens. Sections and subsections open and close one at a time; next to the sections you see the counters of things to do (for example the tickets assigned to you).

### Background jobs
Long operations (exports, reports, manuals) run in the background: progress appears in the **jobs bar** at the top of the page. When a file is ready press its button to download it; you can close the notification when you no longer need it.

### Working offline
If your company allows it, after a login with the network the device remembers you: when the network is missing the app opens on the **Offline work** page. Here you find only the functions that can be used offline (for example recording a clock-in) and what is waiting to be sent; the menu shows the same functions. Collected data stays on the device and is sent by itself as soon as the network is back, without logging in again. To use all the functions press **Sign in** when the network is back.
> The first login always needs the network. Offline access is valid for 30 days, renewed at every login, and is personal to each device: it ends with the logout, with a password change or if the user is disabled.
If the company has turned on the **PIN**, after logging in you choose a 4-6 digit PIN: it is asked to open the **Offline work** page and the offline functions. The PIN stays only on the device (the server does not know it) and is changed from **My devices**. After 5 wrong attempts the offline access of that device is deleted and a login with the network is needed again: data waiting to be sent is not lost.

### Impersonating a user {SuperUser, PowerAdmin, Admin, DealerPowerAdmin, DealerAdmin, FinancialAdvisorPowerAdmin, FinancialAdvisorAdmin, CompanyPowerAdmin, CompanyAdmin}
From the lists of users, dealers, financial advisors and companies the **Impersonate** button lets you enter the application "as" another user, to see what they see or to help them. The path of the impersonated users appears at the top: clicking a name takes you back to that user.
> Operations performed while impersonating are recorded with the user who logged in.

### Company roles {CompanyPowerAdmin, CompanyAdmin}
- **CompanyPowerAdmin**: main administrator; configures the applications and the users' menu.
- **CompanyAdmin**: company administrator.
- **User**: employee or collaborator.

A user can have several roles in the same company (for example CompanyAdmin and User).

@@ /dashboard
The home page after logging in. In the **Ask the assistant** box you can write (or dictate) what you want to do: the assistant opens the right page or performs the operation. Otherwise choose an item from the menu.

@@ /user
Your data: user name, email and language. Here you also change your **password**.
1. Open the item and check your data.
2. To change the password enter the current one and the new one, then confirm.
> If you forgot your password use **Forgot password** on the login page: you will receive an email with a link to set a new one.

@@ /chatpreference
Choose what to show in the button at the bottom right: **None** (no chat or microphone), **Chat**, **Chat + voice** (default) or **Assistant** (the button to turn the assistant on and off appears). The page opens from the menu at the top right (theme and language), item **Chat and voice**; the choice applies only to you, on every device.

@@ /aiaccess
From here you connect an **AI assistant** (Claude Code or Claude Desktop) to nvxapp: the assistant reads your data and answers your questions ("who is present today?", "how much leave do I have left?") with your own permissions. It sees no more than you do.
1. Press **New token**, give the connection a name (for example "Claude Desktop office") and choose the duration.
2. Copy the **token** right away: for security it is shown only once. The same page gives you the Claude Code command and the Claude Desktop configuration, already filled in.
3. Once connected, ask the assistant "who am I in nvxapp?": it answers with your user, the company and the tools it can use.
4. **Revoke** turns off a connection you no longer use or that may have been exposed. The **Call log** shows what the assistant requested.
> The token works like a password: whoever holds it acts in nvxapp on your behalf. Do not share it.
> If you are impersonating another user, the token you create works as that user.
> Until the administrator enables AI access for the company, the assistant connects but sees no tools.
> If the company also allows personal changes, the assistant can clock in or out, request leave or a forgotten clocking, book or cancel one of your bookings and confirm reading one of your documents: it always asks your permission first.
> If the company allows all changes, the assistant can also record or correct other employees' data and approve requests: each such operation is summarised first and runs only after you confirm.
> If you have an administrator role you can ask the assistant to **work as** a user below you ("work as Rossi"): from then on it sees and does what that user can, until you tell it to go back or a few hours pass.
> You can ask the assistant for a report (for example "give me the November vacation plan"): it receives the report data, which you can ask questions about, and gives you a link to download the PDF, valid for a few minutes.
> Each connection has a limit of calls per minute and per day; very long lists reach the assistant only in part, and it suggests narrowing the request.

@@ /offlinedevices
The devices on which you can work offline. Each device receives offline access after a login with the network.
1. Open the item: for each device you see the name, last use, expiry and state; the device you are using is marked.
2. With **Revoke** you immediately turn off the offline access of a device you no longer use or have lost: it will be able to work offline again only after a new login with the network.
3. If the company has turned on the PIN, press **Change PIN** to choose a new one for this device.
> Revoking cannot be undone. Offline access is revoked automatically when you change your password or the user is disabled; the company administrator can revoke it from the user record.
> With **All** you also see devices already revoked or expired.

@@ /companypoweradmin
The page reserved to the company's CompanyPowerAdmin, with information about the company and the active applications.

@@ /companyadmin
The CompanyAdmin page, with information about the company you administer.

@@ /usercompanylist
The company users, with their roles.
1. With **+** you add a user: email, user name and roles.
2. With **Edit** you change roles and data; with **Impersonate** you enter the application as that user.
3. In the list **Options** enable **Show disabled** to also see deactivated users and, if allowed, **Enable deletions**.
> Deletion first shows a summary of what will be removed and asks you to type the user name to confirm.

@@ /customerlist
The company's customers: a single registry used by all applications (attendance jobs, CRM opportunities, customer file in the document management).
1. With **+** you create a customer: company name, type (customer, supplier or both), tax data, address and contacts.
2. After the first save add the **contact persons**; one can be the main contact.
3. A **deactivated** customer stays in the history but is no longer offered in selections: you see it with **Show disabled**.
> A customer used by an application cannot be deleted: the message tells you where it is used. In that case deactivate it.

@@ /companymenurestriction
Here the CompanyPowerAdmin hides from CompanyAdmins and Users the menu items they must not use. System items (login, dashboard, user data) cannot be hidden. Hidden items also disappear from the manuals of those who do not see them.

@@ /aiaccesssetting
Here the CompanyPowerAdmin decides whether the company's users can connect an AI assistant to nvxapp. Access is **off** until you enable it.
1. Turn on **AI access enabled** and choose the **allowed operations** (read only, also the changes users make for themselves, or all changes, including other employees' data and approvals, always with a summary and confirmation).
2. Confirm: from then on the assistants connected by users see the tools of their role.
> With access enabled, the data the assistant reads is sent to the AI provider chosen by the user: consider mentioning it in the employee privacy notice and in the record of processing activities.
> You can turn access off at any time: it applies immediately to all connections, including those created by someone impersonating a user of the company.

@@ /offlinesetting
Here the CompanyPowerAdmin decides whether the company's users can work offline. The function is **on** until you turn it off.
1. With **Offline work enabled** on, after logging in each device receives offline access, valid only to send the data collected with the functions provided.
2. With **PIN on the device** on, at the next login each user chooses a 4-6 digit PIN that is asked to open offline work. The PIN is off by default.
3. Confirm to save.
> Turning the function off immediately invalidates the access already issued in the company.
> The PIN never reaches the server: after 5 wrong attempts the offline access of the device is deleted and the user must log in again with the network; data waiting to be sent is not lost.

@@ /superuser
The basic configuration of the installation, reserved to the SuperUser. At the moment it holds **How to show the plans** and the **Promoter details**. How to show the plans: with **All plans** (default) the site and the subscription offer Free, Standard and Pro; with **Free only** Standard and Pro are not shown and cannot be subscribed, automatic renewal is not offered and the site changes ("Try for free" becomes "Sign up", "Pricing" becomes "Plans", the registration no longer mentions the 30 free days or the credit card). Licences already subscribed do not change.

**Promoter details** (promoter or controller name, service name, contact email, optional certified email (PEC), city or address, project start date): they appear in the public legal pages (About us, Contact and legal notes, Privacy notice, Terms of use, Data processing agreement, ...). An empty field is shown as "to be defined"; the service name, if empty, is the site name. Emails must be valid. Confirm to save, Cancel to leave.

**Operator protections**: **Close new sign-ups** (off by default) makes the server refuse the registration of new companies and firms from the site, and the Registration page shows a message; who had already requested a registration can still confirm it from the link received and existing users do not change. **Disk alert threshold** (default 80%): every 30 minutes the server checks the disk holding the application files and the exports and, when it goes above the threshold, sends you an in-app notification, once per crossing (it re-arms when the disk falls at least 2 points below the threshold); below you see the percentage measured now.

@@ /dealerlist
The dealers. With **+** you create a new one with its first administrator; with **Edit** you change its data; with **Impersonate** you enter the dealer as its administrator.

@@ /userlist
All the users of the application, with their links to dealers, financial advisors and companies. From here the SuperUser can delete a user with all their links.

@@ /companymove
Moves a company from one financial advisor to another, with its users and data.

@@ /licenseforcing
Forces a licence to Pro, reserved to the SuperUser. Choose the dealer, the firm and the company (you can stop at the firm to see the firm's licences): its licences appear with feature, plan, status and expiry. With **Force Pro** the licence behaves as Pro throughout the application, with the features and limits of the Pro plan (users, clients, space, files, versions, AI assistant questions, emails), even when plans are shown as **Free only**. You can add a note. Price, payments, renewal and expiry do not change, and the override only applies while the licence is valid: if it expires or is cancelled it does not keep it alive. Firm licences that cover the company are read only: to override them choose the firm (it applies to all its companies). Confirm saves the changed licences, Cancel leaves the page. The company sees "Pro (forced)" next to its plan in Licence management.

@@ /storagesettings
The document management storage settings: the default warning threshold and the space used by all companies. Each company's space is the one of its Document management licence.

@@ /companystoragelist
The document management space used by each company with an active Document management licence: licence, used space and warnings. From here you change a company's warning threshold; the space changes with the licence.

@@ /poweradmin
The page of the installation PowerAdmin.

@@ /admin
The page of the installation administrators.

@@ /dealerpoweradmin
The DealerPowerAdmin page, with information about the dealer.

@@ /dealeradmin
The DealerAdmin page, with information about the dealer.

@@ /userdealerlist
The administrators of the dealer: add, edit, deactivate or impersonate.

@@ /financialadvisorlist
The financial advisors followed by the dealer.
1. With **+** you create an advisor with its first administrator.
2. In the advisor's card you enable the **applications** it can use.
3. With **Impersonate** you enter the advisor to work on its companies.
> The applications of a company (attendance, CRM, document management) can only be activated by the SuperUser and the dealer's DealerPowerAdmin, from the company card.

@@ /financialadvisorpoweradmin
The FinancialAdvisorPowerAdmin page, with information about the advisor.

@@ /financialadvisoradmin
The FinancialAdvisorAdmin page, with information about the advisor.

@@ /userfinancialadvisorlist
The administrators of the financial advisor: add, edit, deactivate or impersonate.

@@ /companylist
The companies followed by the advisor.
1. With **+** you create a company with its first administrator: a guided procedure collects the basic data.
2. With **Edit** you open the company card (data and active applications).
3. With **Impersonate** you enter the company to work on its behalf.

@@ /ticketlist
Support requests (tickets). With **+** you open a new one choosing the request type, describe the problem and attach files if needed. In the detail you follow the answers, reply or close the ticket. The counter next to the item shows the tickets assigned to you.

@@ /legal
The public legal information and documents of the service (privacy, cookies, terms of use, data processing agreement, sub-processors, use of artificial intelligence, retention and deletion, security, Free plan, FAQ, accessibility). They are visible to everyone, even without login, and from the site footer; each shows its version and last update date at the top. The Free plan limits shown there (users, clients, storage, files, versions, locations, departments, employees without access, AI questions, export retention) are read from the service and never get out of date. Terms of use, privacy notice and data processing agreement have a version decided by the service: the company administrator (CompanyPowerAdmin) accepts them at registration and again at first login after every new version, while every user of a company acknowledges the privacy notice at first login (and after every new version) before using the app; there is no block for SuperUsers, centres and firms.

@@ /tickettypelist
The ticket request types, with the support levels that handle them.

@@ /licensemanagement
The licences of your company (or firm) for Attendance, CRM and Documents: for each function the level (Free, Standard or Pro), whether it is yours or the firm's, the expiry date and the maximum number of users. For a company you also see this month's questions to the AI assistant against the plan limit (when it is reached the assistant says so and starts again next month) and whether the plan includes notification emails: if not, notifications stay in the app, while account emails (registration confirmation, invitation, password recovery) are always sent; the highest plan among the company's licences applies. This month's AI assistant questions also include AI summaries and AI ticket answers, and the length of AI answers depends on the plan; in the notification preferences the email option is disabled if the plan does not include emails. The PowerAdmin subscribes, changes plan, renews and turns on automatic renewal; **Cancel** ends a licence that is no longer needed straight away, so the menu items of that function disappear (the period already paid is not refunded). **Warning**: if the function is not still covered by another licence (the firm's or a bundle), its data is deleted immediately and permanently; the PowerAdmins are notified. When the firm cancels, its companies are notified and keep their data. The payment history is here too. A firm sees the companies covered by its licences. Paying with **PayPal** opens a separate window: complete the payment there and the result appears on this page. If you closed the window, or the browser blocked it, use **Check payment** (next to the pending licence). With the **Free only** plans mode (chosen by the SuperUser) the subscription offers only the Free plan, without automatic renewal, and the history shows only the date and the name of the licence. A licence **forced to Pro** by the SuperUser shows "Pro (forced)" next to the plan subscribed and counts as Pro throughout the application.

@@ /licensecataloglist
The licence price lists: for each subject type (company or firm) and function, the three plans Free, Standard and Pro with monthly and yearly prices and the limits (users, clients, storage, maximum file size and versions per document, AI assistant questions per month, notification emails yes/no, locations, departments and employees without access of the company, days to keep export files). Empty or 0 = unlimited (for export days: files are not deleted automatically). The SuperUser manages the global price lists and the settings; an enabled centre can define its own price lists.

@@ /aidocumentlist
The documentation the AI assistant uses to answer tickets: uploaded documents linked to the request types.

@@ /tickettypeaisetting
For each request type choose whether and how the AI assistant proposes an answer to tickets.

@@ /paymentreport
The licence payments collected by the platform, split by centre, by year or by month: collected, platform fee, centre shares, paid and to be paid. **Detail** opens a centre's statements and payments; from the round button you generate the month's draft statements, prepare the Excel file (downloaded from the jobs bar) and open the settings. A single centre's fee is set from its card (Centres).

@@ /paymentdealer
The licence payments of the centre's customers and the statements with which the platform passes the centre its share: for each month collected amount, fee, centre share and, once transferred, date and reference of the transfer. From the round button you send the summary by email, download PDF and Excel and open the settlement data.

@@ /paymentdealerconfig
The centre's settlement data: platform fee (set by the SuperUser), IBAN, account holder and the administration email that receives statements and summaries.

@@ /paymentsettings
The settings of the centre payments: general platform fee and automatic sending of statements and annual summaries.

@@ /monitoring/summary
The **Monitoring** menu (SuperUser and platform administrators) shows how the platform is used. At the top of every tab choose the **period** and, optionally, **center, firm, company** and **application**: filters are kept when you change tab. The **Summary** shows key figures (active users and companies, sign-ins, pages opened, operations, assistant commands, errors) compared with the previous period, the daily trend, the most active companies and the **idle** ones (active applications but no activity for 14 days).
> Usage data is **per company only**: you cannot see what a single person did. SuperUser traffic and work done in "work as" mode is not counted.

@@ /monitoring/usage
Most used applications, pages and operations, devices (PC, phone, tablet), browser or installed app, hours and days of use. At the bottom, the list of companies with active users and last activity, and the **unused licenses** (applications active but never opened in the period). Click a company to see only its data.

The **AI usage** section shows, for the chosen period, totals by **model** (provider, model, chat or image recognition type, calls, errors, tokens in, out and total) and a table by **company** with chat calls, image calls and tokens, sorted by consumption; calls without a company (system jobs) appear as **System**. Tokens are those reported by the model provider: if it does not report them they stay empty (they are not estimated) and failed calls have no tokens. There is no per-person detail and no estimated cost. The application filter does not apply to these tables.

@@ /monitoring/access
Successful and failed sign-ins, sign-outs, start and end of "work as", with device and address. Failed sign-ins are also grouped by user and by address (useful to spot repeated attempts). The **Never signed in** list shows company users who never signed in since monitoring was enabled.
> Together with Sensitive operations, it is the only tab that shows people: it is meant for security and support.

@@ /monitoring/assistant
Commands executed by the assistant (chat and voice), most used commands, usage by company, misunderstood sentences (with names and numbers masked), questions counted by the plan quota and calls from external AI clients (MCP).

@@ /monitoring/performance
Server call times and counts, slow calls (over one second) and grouped **errors**, from the server and the browser. The **code** of an error is the same the user sees in the "unexpected error" message: use it to find the details in the log.

@@ /monitoring/system
System status: database, uptime, users online now (also by company), memory, free disk, monitoring event queue, last runs of the nightly **jobs** with any errors, rows and retention of the monitoring data.

@@ /monitoring/audit
Sensitive operations: deletions, exports, revocations, licenses, applications, company moves, users and roles, basic configuration, "work as". For each operation: when, who did it (even when working as another user) and on which company.
