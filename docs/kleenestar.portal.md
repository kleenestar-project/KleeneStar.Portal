![KleeneStar](https://raw.githubusercontent.com/kleenestar-project/.github/main/docs/assets/img/banner.png)

# KleeneStar Customer Portal Concept

This document specifies the **Customer Portal** of the **KleeneStar** ecosystem. The portal is the public-facing counterpart to the internal **KleeneStar** WebApp: while the WebApp is the operator surface for service teams, administrators, and content modelers, the portal is the surface through which an organization's end users interact with the modeled content. End users in this context are not employees of the operator, but employees of the **tenants** (e.g., the IT-customer, the requesting business unit, an external contractor).

The portal exposes a deliberately reduced subset of **KleeneStar** to this audience. Internal classes, fields, workflows, and insights are not directly visible; instead, the portal presents pre-curated **request types** (e.g., "report incident", "request access"), pre-defined **templates**, and a personalized list of **issues** (a domain-specific name for objects that arose from a portal submission) the user has created, has access to, or has been invited to. The portal therefore acts as a controlled projection of the underlying object model — every interaction it offers maps to operations defined in `kleenestar.class.md`, `kleenestar.workflow.md`, `kleenestar.form.md`, and `kleenestar.object.md`, but constrained by tenant scope, identity context, and the active permissions profile.

The portal is a self-contained WebExpress application (`KleeneStar.Portal`) that runs alongside the operator WebApp inside the same host. It shares the data layer (`KleeneStarDbContext`), the manager hub (`CoreHub` / `ModelHub`), and the identity model with the WebApp, but ships its own pages, navigation shell, and theme. This separation allows the operator surface and the customer surface to evolve and to be branded independently while remaining a single source of truth for the data they share.

## Lifecycle of an Issue

The functional scope of the portal centers on the lifecycle of a **issue**, which from the data-model perspective is an `IObject` instance of a class that has been declared `Portal-Visible` (see *Permissions Model*). A issue goes through a portal-visible state machine that is a projection of the full workflow defined for its class (see `kleenestar.workflow.md`). The portal collapses internal-only states (e.g., triage, internal review) into the user-facing state `inProgress`, so the customer always sees a coherent, low-noise lifecycle.

The portal-visible states are:

- **Open**: The issue has been created by the requester and is waiting for the service team to start work.
- **In Progress**: The service team is actively working on the issue. Internal sub-states (triage, escalated, on-hold) collapse into this state from the customer's point of view.
- **Waiting on Requester**: The service team has asked the requester for additional information, an approval, or a confirmation. The issue is paused until the requester responds.
- **Resolved**: The service team considers the issue done and proposes a resolution. The requester is asked to confirm it or to say what is still open.
- **Closed**: The issue is finalized: confirmed by the requester, refused, or closed administratively.

The state follows from the workflow, never from the name of a status, which is written in the language of the workspace: a status with an active transition marked `portal.accept` reads *Resolved*, whatever its category. Every other one goes by its category: *to do* reads *Open*, *in progress* and unknown ones *In Progress*, *waiting* reads *Waiting on Requester*, *done* reads *Closed*.

### The answer of the requester

What a requester can answer is part of the workflow. Two post functions mark the transitions meant for them (workflow editor, *Post functions*); they do nothing themselves:

|Mark            |The transition
|----------------|------------------------------------------------------------------------------------
|`portal.accept` |confirms the result, such as *Confirm and close* or *Confirm receipt*
|`portal.reject` |says that something is still open, such as *Reopen* or *Report a problem*; the portal asks for the reason

The portal offers a marked transition under its own name, to the requester alone, while the issue stands in its source state and its guards are met. It is executed by `IWorkflowManager.ExecuteTransition` in the name of the requester, with guards, validators and post functions, in one commit, so automations, approvals, agreements and the audit learn of it like of any other move. A refusal is answered with its reason (`409`). Where the workflow marks nothing, nothing is offered: a finished issue simply reads *Closed*. The templates of the service desk carry the marks; a workflow set up before they existed gets them in the editor.

```
╔══════════════════════════════════════════════════════════════════════════════════════╗
║                       KleeneStar Portal Issue State Diagram                          ║
╠══════════════════════════════════════════════════════════════════════════════════════╣
║                                                                                      ║
║                              ┌──────────────────────────┐                            ║
║                              │  ask requester           │                            ║
║                              │                          │                            ║
║                  ╔══════╗ pickup   ╔═════════════╗  ┌───▼────────────────┐           ║
║              new ║ open ║──────────► in progress ║──┤ waiting on         │           ║
║              ────╚══════╝          ╚═══════╤═════╝  │   requester        │           ║
║                                            │   ▲    └─────────────┬──────┘           ║
║                                            │   └──── reply ───────┘                  ║
║                                            │ propose resolution                      ║
║                                            │                                         ║
║                                       ┌────▼─────┐                                   ║
║                                       │ resolved │                                   ║
║                                       └─┬──────┬─┘                                   ║
║                                  reject │      │ accept                              ║
║                                         │      │                                     ║
║                                         │      ▼                                     ║
║                                         │  ╔════════╗                                ║
║                                         │  ║ closed ║                                ║
║                                         │  ╚════════╝                                ║
║                                         │                                            ║
║                                         └──► (back to in progress)                   ║
║                                                                                      ║
╚══════════════════════════════════════════════════════════════════════════════════════╝
```

The state diagram describes only the portal-visible projection. Operator-side transitions (e.g., escalation, splitting, internal handover) happen on the underlying `IObject` and are propagated to the portal exclusively as state changes of the projected lifecycle and as system entries in the issue history.

## Data Model

The portal does not introduce a new data root. It is a constrained view onto the existing **KleeneStar** Core data model. Each request type tile a customer sees is backed by a `Class` whose declaration enables portal visibility. Each issue is backed by an `Object` of that class. Templates are service requests (see below) and, beside them, forms flagged as portal template. Comments are `Comment` records, attachments are `Attachment` records, and status changes are recorded as `Commit` records.

The portal additionally relies on two relationship concepts that are layered on top of the core model via `Link`:

- **Sharing**: An explicit `Link` between an `Object` (the issue) and an `Identity` (a user from the same tenant) that grants the linked identity read/comment access to the issue without making them the requester. Shared identities appear in the issue's "Shared with" panel.
- **Watching**: A subscription `Link` between an `Identity` and an `Object`. Watchers receive notifications on relevant state and comment events but do not gain additional read rights beyond what their group profile already permits.

Plugins add to the details of an issue by an `IRequestDetailSource` (`KleeneStar.Core/WebPortal`, catalog `IRequestDetailManager`): sections of labels and values beneath the details, such as the device handed out for a request. They are shown to the requester, those the issue is shared with and the service team, not to a colleague who merely finds it among the issues of the organization. A source that fails is logged and left out.

Beside these, the issue detail shows the **relations** of the underlying object (`ObjectRelation`, see `KleeneStar.Core/docs/kleenestar.relation.md`) under *Related issues*: caption as read from this issue's side (the inverse label where it is the target), the far end's key and title linked to its portal page, and its collapsed state. The projection is deliberately narrow - a relation is shown only when its far end is itself a portal issue the caller could open by key (a portal-visible class, read through `ObjectManager` so security levels apply). Links to internal records, to external addresses and obsolete relations stay on the operator side. The portal only reads relations; creating and removing them remains an operator action. `GET /api/1/issues/{issuekey}` carries the same list as `relations`, with the caption as stored (an i18n key for a seeded type).

```
╔══════════════════════════════════════════════════════════════════════════════════════╗
║                             KleeneStar Core Data Model                               ║
╠══════════════════════════════════════════════════════════════════════════════════════╣
║                                                                                      ║
║                         ┌────────────────┬────────────────────────────────┐          ║
║                         │ *              │ *                              │          ║
║                   ┌─────▼────┐     ┌─────▼────┐      ┌──────┐ 1           │          ║
║                   │ Workflow │     │ Priority │      │ Form ├───┐         │          ║
║                   └─────┬────┘     └─────┬────┘      └───┬──┘   │         │          ║
║                         │ *              │ *             │ *    │         │          ║
║                         └────────────────┼───────────────┘      │         │          ║
║                                          │                      │         │          ║
║                                          │ 1                    │ *       │          ║
║          ┌───────────┐ *           * ┌───▼───┐ 1          * ┌───▼───┐ 0,1 │          ║
║          │ Workspace ├───────────────► Class ◄──────────────┤ Field ├─────┘          ║
║          └─────┬─────┘               └───▲───┘              └───▲───┘                ║
║                │ 1                       │ 1                    │ 1                  ║
║                └────────────────────┐    │                      │                    ║
║                                     │ *  │ *                    │ *                  ║
║    ┌───────────┐  ┌──────┐ *    2 ┌─▼────┴─┐ 1            * ┌───┴───┐                ║
║    │ Dashboard │  │ Link ├────────► Object ├────────────────► Value │                ║
║    └─────┬─────┘  └──────┘        └─▲────▲─┘                └───▲───┘                ║
║          │ 1                        │ 1  │ 1                    │ 1                  ║
║          │              ┌───────────┘    │                      │                    ║
║          │ *            │ *              │ *                    │ *                  ║
║     ┌────▼───┐     ┌────┴────┐      ┌────┴────┐         ┌───────┴───────┐            ║
║     │ Widget │     │ Comment │      │ Version │         │ FileReference │            ║
║     └────────┘     └─────────┘      └─────────┘         └───────────────┘            ║
║                                                                                      ║
╚══════════════════════════════════════════════════════════════════════════════════════╝
```

An issue the customer sees is therefore the tuple `(Object, Class, Workflow, Priority, Form, [Values], [Comments], [Versions], [FileReferences], [Links])`. The portal renders this tuple as a single coherent vertical timeline with an attached side panel for participants and metadata.

## Software Architecture

The class diagram of this chapter shows the design. The managers have the interfaces it names; the data types it draws as interfaces are plain entity classes of `KleeneStar.Model` in the code (`IClass` = `Class`, `IComment` = `Comment`, `IFileReference` = `Attachment`, `IGroup` = `Group`, `IObject` = `Object`, `IPermissionsProfile` = `PermissionAssignment`, `IPriority` = `Priority`, `IValue` = `Value`, `IVersion` = `Commit`, `IWorkflowState` = `Status`, `IWorkspace` = `Workspace`).

The application's architecture follows the same modular, decoupled design used elsewhere in **KleeneStar**. At its core is the `PortalManager`, which is exclusively responsible for orchestrating the portal-visible projection of objects and the portal-specific concerns (request type catalog, sharing, watching, resolution acceptance). Through the `IPortalManager` interface, it exposes a controlled API to portal pages and to integrations.

The `PortalManager` does not own the underlying data — issues are still `Object` entities owned by the `ObjectManager`, classes by the `ClassManager`, comments by their respective managers, etc. Instead, the `PortalManager` composes these underlying managers into the portal-specific use cases:

- Resolving the **request type catalog** for the current identity by filtering the classes by their flag `Class.PortalVisible` and by the active workspace/tenant context.
- Resolving the **template list** for a given request type from the service requests of the class and from its forms flagged `Form.PortalTemplate`.
- Building an **issue projection** for a given `IObject`, including the collapsed lifecycle state, the requester, the participants (shared, watching), and the visibility-filtered timeline of comments and versions.
- Serving as the entry point for the portal-only mutations: `CreateIssue`, `AddComment`, `ShareIssue`, `Watch`, `Unwatch`, `AcceptResolution`, `RejectResolution`.

For reactive, loosely coupled communication, the `PortalManager` provides the events `IssueCreated`, `IssueUpdated`, `IssueShared`, `IssueWatched`, `IssueUnwatched`, `IssueResolutionProposed`, `IssueResolutionAccepted`, `IssueResolutionRejected`, and `IssueClosed`. They are ordinary .NET events of `IPortalManager`, raised in the process that made the change.

```
╔KleeneStar.Portal═════════════════════════════════════════════════════════════════════╗
║                                                                                      ║
║                              ┌────────────────────┐                                  ║
║                              │ <<Interface>>      │                                  ║
║                              │ IComponentManager  │                                  ║
║                              ├────────────────────┤                                  ║
║                              └────────Δ───────────┘                                  ║
║                                       ¦                                              ║
║                     ┌─────────────────┴─────────────────────┐                        ║
║                     │ <<Interface>>                         │                        ║
║         ┌-----------┤ IPortalManager                        │                        ║
║         ¦           ├───────────────────────────────────────┤                        ║
║         ¦           │ IssueCreated:Event                    │                        ║
║         ¦           │ IssueUpdated:Event                    │                        ║
║         ¦           │ IssueCommented:Event                  │                        ║
║         ¦           │ IssueShared:Event                     │                        ║
║         ¦           │ IssueWatched:Event                    │                        ║
║         ¦           │ IssueResolutionProposed:Event         │                        ║
║         ¦           │ IssueResolutionAccepted:Event         │                        ║
║         ¦           │ IssueResolutionRejected:Event         │                        ║
║         ¦           │ IssueClosed:Event                     │                        ║
║         ¦           ├───────────────────────────────────────┤ 1                      ║
║         ¦           │ RequestTypes:                         ├───────┐                ║
║         ¦           │   IEnumerable<IRequestType>           │       │                ║
║         ¦           │ Issues:IEnumerable<IIssue>            │       │                ║
║         ¦           ├───────────────────────────────────────┤       │                ║
║         ¦           │ GetRequestTypes(IIdentity):           │       │                ║
║         ¦           │   IEnumerable<IRequestType>           │       │                ║
║         ¦           │ GetIssues(IIdentity, scope):          │       │                ║
║         ¦           │   IEnumerable<IIssue>                 │       │                ║
║         ¦           │ CreateIssue(IRequestType,             │       │                ║
║         ¦           │   ITemplate?, payload):IIssue         │       │                ║
║         ¦           │ ShareIssue(IIssue,                    │       │                ║
║         ¦           │   IEnumerable<IIdentity>):IIssue      │       │                ║
║         ¦           │ Watch(IIssue, IIdentity):IIssue       │       │                ║
║         ¦           │ Unwatch(IIssue, IIdentity):IIssue     │       │                ║
║         ¦           │ AcceptResolution(IIssue):IIssue       │       │                ║
║         ¦           │ RejectResolution(IIssue,              │       │                ║
║         ¦           │   String reason):IIssue               │       │                ║
║         ¦           └───────────────────────────────────────┘       │                ║
║         ¦                                                           │                ║
║         ¦              ┌────────────────────────────────┐           │                ║
║         ¦              │ <<Interface>>                  │           │                ║
║         ¦              │ <<from KleeneStar.Core>>       │           │                ║
║         ¦              │ IObject                        │           │                ║
║         ¦              ├────────────────────────────────┤           │                ║
║         ¦              │ Id:Guid                        │           │                ║
║         ¦              │ Key:String                     │           │                ║
║         ¦              │ Summary:String                 │           │                ║
║         ¦              │ Description:String             │           │                ║
║         ¦              │ Class:IClass                   │           │                ║
║         ¦              │ Workspace:IWorkspace           │           │                ║
║         ¦              │ State:IWorkflowState           │           │                ║
║         ¦              │ Values:IEnumerable<IValue>     │           │                ║
║         ¦              │ Created:DateTime               │           │                ║
║         ¦              │ Updated:DateTime               │           │                ║
║         ¦              │ PermissionsProfiles:           │           │                ║
║         ¦              │   IEnumerable<                 │           │                ║
║         ¦              │     IPermissionsProfile>       │           │                ║
║         ¦              └───────────────△────────────────┘           │                ║
║         ¦                              ¦  extends                   │                ║
║         ¦                              ¦                            │                ║
║         ¦       ┌──────────────────────┴─────────────┐ *            │                ║
║         ¦       │ <<Interface>>                      ◄──────────────┘                ║
║         ¦       │ IIssue : IObject                   │ ┌────────────────────┐        ║
║         ¦       ├────────────────────────────────────┤ │ <<Enum>>           │        ║
║         ¦       │ PortalState:PortalIssueState       │ │ PortalIssueState   │        ║
║         ¦       │ Priority:IPriority                 │ ├────────────────────┤        ║
║         ¦       │ RequestType:IRequestType           │ │ Open               │        ║
║         ¦       │ Requester:IIdentity                │ │ InProgress         │        ║
║         ¦       │ Assignee:IGroup                    │ │ WaitingOnRequester │        ║
║         ¦       │ SharedWith:IEnumerable<IIdentity>  │ │ Resolved           │        ║
║         ¦       │ Watchers:IEnumerable<IIdentity>    │ │ Closed             │        ║
║         ¦       │ Comments:IEnumerable<IComment>     │ └────────────────────┘        ║
║         ¦       │ History:IEnumerable<IVersion>      │                               ║
║         ¦       │ Attachments:                       │                               ║
║         ¦       │   IEnumerable<IFileReference>      │                               ║
║         ¦       └─────────────────Δ──────────────────┘                               ║
║         ¦                         ¦                                                  ║
║         ¦ create ┌────────────────┴───────────────────┐                              ║
║         └--------► Issue : Object                     │                              ║
║                  ├────────────────────────────────────┤                              ║
║                  │ ...inherits all members of Object  │                              ║
║                  │   plus the IIssue extension members│                              ║
║                  └────────────────────────────────────┘                              ║
║                                                                                      ║
╚══════════════════════════════════════════════════════════════════════════════════════╝
```

The `PortalManager` is registered as an `IComponentManager` and is resolved through the `CoreHub` via the standard `ComponentHub.GetComponentManager<T>()` pattern (see `CLAUDE.md`). It is wired up in the `KleeneStarApplication` constructor alongside the other managers and exposes its facade on `CoreHub.Portal`.

An issue is not a separate entity from `IObject` — it is the same entity, surfaced under a different vocabulary and enriched with portal-specific projections. The `IIssue` interface inherits from `IObject` defined in `KleeneStar.Core` and adds members that are only meaningful in the portal context: the collapsed `PortalState` (a projection of the category of its workflow state), the resolved `Requester` and `Assignee`, the `SharedWith` and `Watchers` identity sets, and the collections `Comments`, `History`, and `Attachments` that the core data model links to the object via `Comment`, `Commit`, and `Attachment`. The concrete `Issue` class likewise inherits from `Object` and is constructed by the `PortalManager` from an existing `IObject` plus the portal-side enrichment data — no new persistence root is introduced.

Issues are searched by the database, narrowed to what the calling identity may see; there is no search index beside it.

Every relevant action is logged by the integrated audit system. Audit entries record the timestamp, the calling identity, the affected issue key, the action type, and — for sharing/watching/resolution-acceptance actions — the affected secondary identity. This is the same audit pipeline used by the operator WebApp; the portal does not maintain a separate trail.

## UI Concepts and Pages

The following UI mockups translate the abstract data models and lifecycle rules of the portal into a concrete and tangible end-user experience. The goal is a deliberately calm, low-density interface that requires no training: the entire portal can be operated by an end user who is not a **KleeneStar** specialist. All UI patterns are consistent with the portal's design system (`portal.css`) and intentionally diverge from the operator WebApp shell to make the audience switch obvious to anyone using both surfaces.

These mockups serve as a blueprint for the final design and specify navigation, the arrangement of controls, and the display of system states. They illustrate how end users are guided through their primary tasks: discovering a request type, submitting a request, tracking its progress, collaborating with their colleagues on it, and confirming its resolution.

### Portal Login (Page)

The portal entry point is a focused login screen. It supports password-based authentication for accounts owned by the portal and federated sign-in via the tenant's configured SSO providers (typically Microsoft and Google). A "stay signed in" option and a password reset link complete the standard set. An account with a second factor is asked for its code in a dialog, the same as in the core (`KleeneStar.Core/docs/kleenestar.authentication.md`). Where the installation requires its identity provider, the sign-in offers it first and keeps the password as the emergency access of the administrator. The page is intentionally free of operator-side branding or navigation — a customer arriving at the portal must perceive it as their service portal, not as a back-office tool.

```
╔PortalLoginPage═══════════════════════════════════════════════════════════════════════╗
║                                                                                      ║
║                                                                                      ║
║                          ┌────────────────────────────────┐                          ║
║                          │ * KleeneStar                   │                          ║
║                          ├────────────────────────────────┤                          ║
║                          │                                │                          ║
║                          │ Welcome back                   │                          ║
║                          │ Sign in to the service portal  │                          ║
║                          │                                │                          ║
║                          │ Email                          │                          ║
║                          │ [ anna.becker@acme.com       ] │                          ║
║                          │                                │                          ║
║                          │ Password                       │                          ║
║                          │ [ ••••••••                   ] │                          ║
║                          │                                │                          ║
║                          │ [✓] Stay signed in   Forgot?   │                          ║
║                          │                                │                          ║
║                          │ [        Sign in             ] │                          ║
║                          │                                │                          ║
║                          │ ─────────── or ──────────────  │                          ║
║                          │                                │                          ║
║                          │ [ Continue with Microsoft    ] │                          ║
║                          │ [ Continue with Google       ] │                          ║
║                          │                                │                          ║
║                          └────────────────────────────────┘                          ║
║                                                                                      ║
╚══════════════════════════════════════════════════════════════════════════════════════╝
```

### Portal Home (Page)

The home page is the primary landing experience after login. It answers the question "What does the user want to do next?" with two stacked answers: pick a request type to start a new issue, or open one of the user's recent issues. The header greets the user by first name to confirm the active identity. A search bar above the request-type grid spans both templates and existing issues, providing a single jump-off point for navigation.

```
╔PortalShell═══════════════════════════════════════════════════════════════════════════╗
║┌Topbar──────────────────────────────────────────────────────────────────────────────┐║
║│ * KleeneStar · Service Portal     Home | My Issues | Organization       [Σ][?][AB] │║
║└────────────────────────────────────────────────────────────────────────────────────┘║
║┌Page──Home──────────────────────────────────────────────────────────────────────────┐║
║│                                                                                    │║
║│  How can we help, Anna?                                                            │║
║│  Pick a template or browse all request types.                                      │║
║│                                                                                    │║
║│  [ Search templates or issues…                                                   ] │║
║│                                                                                    │║
║│  REQUEST TYPES                                                                     │║
║│  ┌──────────────────┐ ┌──────────────────┐ ┌──────────────────┐                    │║
║│  │ ⚡ Report incid. │ │ + Request access │ │ ⚙ Service req.  │                    │║
║│  │ Service is down… │ │ Licenses, accs.  │ │ Configuration…   │                    │║
║│  │ □ 3 templates    │ │ □ 3 templates    │ │ □ 2 templates    │                    │║
║│  └──────────────────┘ └──────────────────┘ └──────────────────┘                    │║
║│  ┌──────────────────┐ ┌──────────────────┐ ┌──────────────────┐                    │║
║│  │ ⓘ Question/advc. │ │ ▤ Document/ctr.  │ │ ✸ Feedback/idea │                    │║
║│  │ General questions│ │ Contracts, orders│ │ Improvements     │                    │║
║│  │ □ 2 templates    │ │ □ 2 templates    │ │ □ 1 template     │                    │║
║│  └──────────────────┘ └──────────────────┘ └──────────────────┘                    │║
║│                                                                                    │║
║│  RECENTLY BY YOU                                                                   │║
║│  ┌──────────────────────────────────────────────────────────────────────────────┐  │║
║│  │ Key        | Title                          | Status   | Prio | Updated      │  │║
║│  │------------|--------------------------------|----------|------|--------------│  │║
║│  │ INC-2041   | Outlook not receiving mail     | InProg.  |  P2  | 2h ago       │  │║
║│  │ REQ-1284   | Office 365 license new hire    | Waiting  |  P3  | 1d ago       │  │║
║│  │ INC-2025   | Printer prints stripes         | Open     |  P3  | 5h ago       │  │║
║│  └──────────────────────────────────────────────────────────────────────────────┘  │║
║│                                                                                    │║
║└────────────────────────────────────────────────────────────────────────────────────┘║
╚══════════════════════════════════════════════════════════════════════════════════════╝
```

### Service Portals

The installation offers several portals (`ServicePortal`): a name, a key (the address `/services/{key}`), a description (editor document), an icon, an optional background picture of its card, a state and two audience lists. An active portal is visible to administrators always; to everybody else when they belong to one of its tenants (if any are named) **and** to one of its groups (if any are named). A visitor who is not signed in sees it only when the anonymous group is named. The home page shows the visible portals as cards.

### Service Requests

A service request is a template of an issue that customers can order. It is a core `Template` marked `ServiceRequest` (no second template concept), so the service team finds it in the object wizard too. It belongs to a portal-visible class and is offered under that class's request type, also under the request types of its further classes (`TemplateClass`), as long as its state is *Active*. It can belong to several portals (`Template.PortalIds`); one naming none is offered in every portal.

It carries a name (unique among all templates; its slug is the `templateKey`), an icon, the description on the card, and the presets `Summary`, `Description` and `Priority`. Creating an issue from it takes the preset wherever the requester supplied nothing (an optional field sent empty is left empty), applies a preset security level of the class, and writes further field presets onto the new object (workflow, avatar and password fields excepted).

**The request form** is set up per service request (`Template.PortalFields`): the text and the urgency, and any of the class's fields of the types text, multiline, rich text, number, date, boolean, selection, radio, choice and tag, each *hidden*, *read only*, *optional* or *required*, with a default value, in the order chosen. A field that is not listed is hidden. The server enforces it: values of fields that cannot be entered are ignored, a missing required value, the urgency included, is refused (409), and so is a value another object has in a unique field; a preset of such a field is left out once it is taken. A `templateKey` that names no template offered to the caller is answered with 404, never with a blank request.

An issue starts in the state its workflow starts in, and is written with all its values in one commit, so an approval its first state asks for, and every rule that reacts to a new object, finds it complete. Keys of portals, request types and service requests keep the letters of their names in every language (`ger-geräteantrag`); the parameters of the pages (`RequestTypeKeyParameter` and its siblings) decode them from the path.

### Maintaining Portals and Service Requests

Both are maintained in **KleeneStar**, not in the portal: *Settings → General → Portals* and *Service Requests*, by administrators of the installation. The cog of the portal's header leads to the KleeneStar settings for them (`VisualTreePortal`). The logic is the core's `ServicePortalManager`; the portal only reads. Both lists are views like the others (table and list with preview, search, quickfilters, paging). A portal that service requests belong to cannot be deleted, nor a service request a template hierarchy uses. A service request is created, edited and copied in a wizard: master data, the presets of a new issue, and the form, built in a slim form editor (`kleenestar.core.portal.form.js`).

### Knowledge Base

A service portal can have a knowledge base: articles that answer a question before a request is made. They are no data of their own but documents the service team writes in **KleeneStar**; the portal names the classes they belong to (`ServicePortal.KnowledgeClassIds`, *Settings → General → Portals*, field *Knowledge base*). Several portals can name the same class. A portal naming none has no knowledge base and shows nothing of it.

**Naming a class opens its articles to everybody who sees the portal**, without a right on the workspace: that is the point of a knowledge base and the reason why only administrators of the installation choose the classes. What is opened is narrow (`PortalManager.Knowledge.cs`):

- Offered are classes of the kind *document* with the renderer *prose* that are active, not abstract and lie in a workspace in use, neither personal nor abstract (`ServicePortalManager.GetKnowledgeClasses`). A class that stops being one, because its workspace is archived for example, stays named and shows nothing.
- An article is **published**: its workflow stands in a state of the category *done*. In a class without a workflow every document is an article. An object without a state, or in one the class does not know, is not published.
- A **security level** keeps an article from everybody its groups do not name, in the portal as elsewhere.
- The home page of a workspace is no article, neither are archived objects.

Everything else is answered as if it did not exist: a draft, an article of another portal, a portal the caller does not see.

**The area** (`/services/{portalKey}/knowledge`) is a tab beside the requests of the portal (`ServicePortalHead`; a portal without a knowledge base has no tabs). It is a search over the articles. Every word must occur in the title, the key or the text; case, accents and the usual endings of German and English words do not matter (`KnowledgeText`), and a word in the title ranks first. Without words all articles are listed, the one changed last first. They are shown as the news of the start page of KleeneStar are (`ControlDataFeed`): title, key and date of the last change, pictures and the beginning of the text, or the passage a word was found in. A button below adds the next five; what is already read stays on the page. The feed of the framework knows no search, so every search starts a new one (`KnowledgeFeed`, `kleenestar.portal.knowledge.feed.js`).

**The reading view** (`/services/{portalKey}/knowledge/{articleKey}`) shows title, key, date of the last change and text: no comments, labels, properties or history, and no way to edit. The way back to the knowledge base stands before the title, *Share* at the end of its row, and the like below the text. Liking and sharing are offered to signed-in readers; a visitor sees how many like the article. A reference to another article of the same knowledge base leads to its page in the portal; any other object is told by its key. The pictures in the text are shown to whoever may read the article.

- **Like.** It is the same like the service team sees on the document in KleeneStar (`IObjectManager.SetLike`), given through an endpoint of the portal, since that of the core asks for a right on the workspace. The entries of the area show the number and take a like as well.
- **Share** (`/services/{portalKey}/knowledge/{articleKey}/share`) tells others about the article and opens nothing. Offered are the people, groups and organizations a request can be shared with. Accounts that do not see the portal or are not cleared for the article are left out (`PortalManager.ShareKnowledgeArticle`); when nobody remains, the dialog says so. The recipients find a notification that leads to the article in the portal, with the comment of whoever shares, and with a mail server configured a mail on request (`ObjectShareNotices` with a `SharePlace`). Addresses outside are not offered, because anybody who sees the portal may share.

**Solutions before a request is made.** A new request starts with the question what the problem is, in the wizard as well as behind a card (`RequestWizardSteps`). While the answer is written, the articles that may solve it appear below (`KnowledgeSolutions`, `kleenestar.portal.knowledge.solutions.js`), looked up in the knowledge bases of every portal the caller sees. Here not every word has to occur: words that carry no meaning are left out, and an article counts when it mentions at least a quarter of the others, three of them at most. The articles are shown five to a page; more words about the problem narrow them. An article opens in the dialog itself, with a button *Back*; a link in it to another article opens there too, every other one in a new tab. Nothing that was entered is lost.

*Next* stays locked while nothing was entered, while the articles are searched, while one is read, and as long as articles were found and the requester has not confirmed that none of them solves the problem. Where no article fits, the way is open. The confirmation holds for the problem it was given for; a changed one is searched again. A search that fails keeps nobody from making a request. What somebody writes about their problem is posted, never put into an address, and is stored with the request only.

The answer then fills the form (`RequestProblem`): the title takes the first line, a long one cut at the end of a sentence or a word, and when the title does not hold everything, the description takes the whole text, ahead of what the service request presets. A form without a description puts as much as fits into the title. Without an answer the title of the service request stands. Whoever goes back and changes the problem finds title and description changed with it, unless they were edited by hand.

### Forms of the Portal

Every form on a portal page is a `ControlDataForm` over its REST endpoint: the endpoint answers the load (`GET ?mode=`) and takes the values by `POST`, as JSON or as form data. A `ControlModalForm` stays hidden until something opens it and must not be used as page content. Actions on the issue page (accept, reject, share, visibility) open those pages in the dialog `modal-form`; comments and watching are forms on the page itself. The title of a form (`PortalFormTitle`) is text only: the dialog shows the icon of the button that opened it, else the one the loaded page names (`PortalPageIconFragment`; for a request the icon of its service request or request type). A template is opened at `/types/{requestTypeKey}/new/{templateKey}`.

### Texts

Descriptions and comments are documents of the editor and shown in its reading view; a description a request form shows read-only is, too. An object a text references is told by its key (`ObjectReferences`). The add-ons of the core read from endpoints the portal does not have and are left out. Those of plugins are shown: one whose plugin names the portal's application as well, such as the formulas of KleeneStar.Math, is drawn and offered by the editor as in KleeneStar; any other is shown by the picture or the formula it has stored (`IncludeEditorAddons`, `kleenestar.editoraddons.md`, *Without its plugin*). Cards and lists show plain text and no add-ons.

The pictures of a request, those of add-ons included, are shown to everybody who sees the request, without a right on its workspace, as far as they stand in the description or in a comment that reaches the reader (`PortalManager.ShowsAttachment`, contributed to the core as `PortalAttachmentAudience`). A comment counts when its author uploaded the file or belongs to the service team: an address somebody typed opens nothing. Files of internal comments and the download stay with those who may open the object. A picture in the preset description of a request form or in the description of a service portal belongs to no request: a reader without a right on the object it is attached to does not see it. Those in an article of a knowledge base follow the article.

### Choosing a New Request

A new request is chosen from cards with a search box: on `/catalog` (the *New request* links) across all request types, on `/types/{requestTypeKey}` for one. The cards are the service requests, the portal templates and a blank request per type, served by `GET /api/1/requesttemplates` (`type`, `q` over name, description and request type). A card opens the create form in the dialog `modal-form`.

### Header

Signed in, the header carries **Create** (the wizard at `/newrequest`: say what the problem is and look at the articles that may solve it, choose the portal, then one of its service requests from cards with a search, details, visibility; blank requests and request forms belong to no portal and stand under *Other request*; the steps that depend on an answer are rendered by `POST /api/1/requestwizard?part=` with `choice` or `details`), the **bell** (latest notifications, all of them at `/notifications`) and **Help** (`/help`). The bell shows what the core notification center records, which today is addressed to the identity that caused the event.

### Template Picker (Modal)

Selecting a request-type tile opens a modal that lists the templates available for that type and offers a "blank request" escape hatch. Templates are pre-bound forms that reduce the number of decisions the user has to make; a template carries a title, a short description, and (after selection) prefilled values for the form behind it.

```
╔PortalShell═══════════════════════════════════════════════════════════════════════════╗
║┌Topbar──────────────────────────────────────────────────────────────────────────────┐║
║│ * KleeneStar · Service Portal     Home | My Issues | Organization       [Σ][?][AB] │║
║└─────╔TemplatePickerModal═════════════════════════════════════════════════════╗─────┘║
║┌Page─║ ⚡ Report incident                                                 [X] ║─────┐║
║│     ║ Pick a template to start quickly.                                      ║     │║
║│     ╠════════════════════════════════════════════════════════════════════════╣     │║
║│     ║ ┌───────────────────────────────────────────────────────────────────┐  ║     │║
║│     ║ │ □ Email is not working                                        ›   │  ║     │║
║│     ║ │   Sending or receiving is blocked.                                │  ║     │║
║│     ║ ├───────────────────────────────────────────────────────────────────┤  ║     │║
║│     ║ │ □ VPN drops the connection                                    ›   │  ║     │║
║│     ║ │   Connection drops repeatedly.                                    │  ║     │║
║│     ║ ├───────────────────────────────────────────────────────────────────┤  ║     │║
║│     ║ │ □ Application crashes                                         ›   │  ║     │║
║│     ║ │   Software hangs or freezes.                                      │  ║     │║
║│     ║ ├╴------------------------------------------------------------------┤  ║     │║
║│     ║ │ + Blank request                                                   │  ║     │║
║│     ║ │   Start without a template.                                       │  ║     │║
║│     ║ └───────────────────────────────────────────────────────────────────┘  ║     │║
║│     ╚════════════════════════════════════════════════════════════════════════╝     │║
║└────────────────────────────────────────────────────────────────────────────────────┘║
╚══════════════════════════════════════════════════════════════════════════════════════╝
```

### Create Issue (Modal)

After picking a template (or "blank request"), the user is presented with the create-issue modal. The modal carries the icon and the name of the request as its header, ensuring the user never loses context. It is a wizard: it asks what the problem is, shows the knowledge articles that may solve it (see *Knowledge Base*), and only then the form drawn below, already filled with what was said, and the question who may see the request. The form itself is intentionally minimal: short title, optional details, and an urgency selector that translates immediately into an expected response time displayed below the form. Submitting the form persists the issue via `PortalManager.CreateIssue` and returns the user to a confirmation state showing the freshly-issued issue key.

```
╔PortalShell═══════════════════════════════════════════════════════════════════════════╗
║┌Topbar──────────────────────────────────────────────────────────────────────────────┐║
║│ * KleeneStar · Service Portal     Home | My Issues | Organization       [Σ][?][AB] │║
║└─────╔CreateIssueModal════════════════════════════════════════════════════════╗─────┘║
║┌Page─║ ⚡ Report incident                                                 [X] ║─────┐║
║│     ║ A service is unreachable or faulty.                                    ║     │║
║│     ╠════════════════════════════════════════════════════════════════════════╣     │║
║│     ║ Short description *                                                    ║     │║
║│     ║ [ e.g. Outlook is not receiving external mail                        ] ║     │║
║│     ║                                                                        ║     │║
║│     ║ Details                                                                ║     │║
║│     ║ [ What happened? Steps to reproduce?                                 ] ║     │║
║│     ║ [                                                                    ] ║     │║
║│     ║                                                                        ║     │║
║│     ║ Urgency                                                                ║     │║
║│     ║ [ P3 — Normal                                                        ▼]║     │║
║│     ║                                                                        ║     │║
║│     ║ ⓘ Expected response: 1 business day                                   ║     │║
║│     ╠════════════════════════════════════════════════════════════════════════╣     │║
║│     ║                                              [Cancel]  [Submit]        ║     │║
║│     ╚════════════════════════════════════════════════════════════════════════╝     │║
║└────────────────────────────────────────────────────────────────────────────────────┘║
╚══════════════════════════════════════════════════════════════════════════════════════╝
```

### Issue List (Page)

The "My Issues" and "Organization" pages share a single list component differing only in scope. *My Issues* shows issues the user created or was added to. *Organization* shows all issues within the user's tenant that the active permissions profile permits them to see. A textual search filters by issue key and title; status chips above the list act both as filters and as a counter strip — each chip carries the number of issues in that state for the active scope. Clicking an issue row opens the issue drawer (see below) without navigating away, preserving the list as context.

```
╔PortalShell═══════════════════════════════════════════════════════════════════════════╗
║┌Topbar──────────────────────────────────────────────────────────────────────────────┐║
║│ * KleeneStar · Service Portal     Home | MY ISSUES | Organization       [Σ][?][AB] │║
║└────────────────────────────────────────────────────────────────────────────────────┘║
║┌Page──IssueList─────────────────────────────────────────────────────────────────────┐║
║│                                                                                    │║
║│  My Issues                                                   [+ New request]       │║
║│  Issues you created or are participating in.                                       │║
║│                                                                                    │║
║│  [ Search by key or title…                                                       ] │║
║│                                                                                    │║
║│  [All 3] [Open 1] [InProg. 1] [Waiting 1] [Resolved 0] [Closed 0]                  │║
║│                                                                                    │║
║│  ┌──────────────────────────────────────────────────────────────────────────────┐  │║
║│  │ Key       | Title                  | Status   | Prio | Updated | Shared      │  │║
║│  │-----------|------------------------|----------|------|---------|-------------│  │║
║│  │ INC-2041  | Outlook not receiv…    | InProg.  | P2   | 2h ago  | [MS][LP]    │  │║
║│  │ REQ-1284  | Office 365 license …   | Waiting  | P3   | 1d ago  |             │  │║
║│  │ INC-2025  | Printer prints stripes | Open     | P3   | 5h ago  | [TR]        │  │║
║│  └──────────────────────────────────────────────────────────────────────────────┘  │║
║│                                                                                    │║
║└────────────────────────────────────────────────────────────────────────────────────┘║
╚══════════════════════════════════════════════════════════════════════════════════════╝
```

### Issue Detail (Drawer)

Opening an issue slides a right-hand drawer over the current list, preserving navigation state. The drawer's header carries the issue key, the current status pill, the priority pill, and the inline actions *Watch / Watching*, *Share*, and close. The body splits into a vertical conversation stream (description + comments + system entries) on the left and a participant/metadata side panel on the right.

While the workflow lets the requester confirm a result, a banner at the top of the conversation invites them to review it. The actions above it carry the names of the transitions (see *The answer of the requester*): one **confirms** the result, the other sends the issue back with a mandatory reason. System entries (status changes, share events, watch events, resolution events) are styled distinctly so they read as machine narration, not as human messages.

The composer below the timeline supports two visibilities: *Public* — the default — produces a comment visible to the requester, the service team, and everyone the issue is shared with. *Service team only* is offered to the service team alone (an operator-side account opening the issue in the portal) and limits a comment to the service team: a customer — the requester included — never reads it and cannot write one (`CommentAudience`, see `KleeneStar.Core/docs/kleenestar.comment.md`). `⌘+Enter` submits.

```
╔PortalShell═══════════════════════════════════════════════════════════════════════════╗
║┌Topbar──────────────────────────────────────────────────────────────────────────────┐║
║│ * KleeneStar · Service Portal     Home | My Issues | Organization      [Σ][?][AB]  │║
║└────────────────────────────────────────────────────────────────────────────────────┘║
║┌Page──IssueList─────────────────╔IssueDrawer═════════════════════════════════════════║
║│                                ║ INC-2041 [ InProg. ] [ ● P2 ]    [Watch][Share][X] ║
║│  My Issues                     ║ Outlook not receiving external mail                ║
║│  …                             ║ □ Incident · by Anna Becker · created 2026-04-30   ║
║│                                ║ · Service Desk · Tier 2                            ║
║│  ┌─────────────────────────┐   ╠════════════════════════════════════════════════════║
║│  │ INC-2041 …              │   ║┌Stream─────────────────────┐┌Side────────────────┐ ║
║│  │ REQ-1284 …              │   ║│ DESCRIPTION               ││ DETAILS            │ ║
║│  │ INC-2025 …              │   ║│ Since this morning, no…   ││ Type    Incident   │ ║
║│  └─────────────────────────┘   ║│                           ││ Owner   Tier 2     │ ║
║│                                ║│ HISTORY · 4 entries       ││ Created 2026-04-30 │ ║
║│                                ║│ [AB] Anna Becker · yest.  ││ Updated 2h ago     │ ║
║│                                ║│      Restarted Outlook,…  │└────────────────────┘ ║
║│                                ║│ [MS] Markus · Service Desk│┌Requester───────────┐ ║
║│                                ║│      Hi Anna, we're chec… ││ [AB] Anna Becker   │ ║
║│                                ║│ [AB] Anna · yesterday     ││      anna@acme.com │ ║
║│                                ║│      Just did that.       │└────────────────────┘ ║
║│                                ║│ [KS] System · today 08:30 │┌Shared with (2)─────┐ ║
║│                                ║│      Status changed:…     ││ [MS] Markus        │ ║
║│                                ║│                           ││ [LP] Lara          │ ║
║│                                ║│┌Composer──────────────────┤│ + Add person       │ ║
║│                                ║││ ✎ Add reply             │└────────────────────┘ ║
║│                                ║││ [Public][Team only]      │┌Watchers (2)────────┐ ║
║│                                ║││ [ Write a comment…     ] ││ [AB] Anna          │ ║
║│                                ║││                          ││ [MS] Markus        │ ║
║│                                ║││ [+][☺]    ⌘+Enter [Send] ││ ◉ Stop watching   │ ║
║│                                ║│└──────────────────────────┘└────────────────────┘ ║
║│                                ╚═══════════════════════════════════════════════════║
║└────────────────────────────────────────────────────────────────────────────────────┘║
╚══════════════════════════════════════════════════════════════════════════════════════╝
```

### Share Issue (Modal)

The share modal is reachable from the drawer header. It allows the requester (or any identity that already has share rights on the issue) to add additional identities from the same tenant as readers/commenters. A type-ahead input matches against name and email of the tenant directory. Already-shared identities are listed as a read-only block below the input. A copyable shareable link is offered as a convenience for users who want to paste the issue location into chat — opening the link still requires the recipient to authenticate and to be authorized.

```
╔PortalShell═══════════════════════════════════════════════════════════════════════════╗
║┌Topbar──────────────────────────────────────────────────────────────────────────────┐║
║│ * KleeneStar · Service Portal     Home | My Issues | Organization       [Σ][?][AB] │║
║└─────╔ShareIssueModal═════════════════════════════════════════════════════════╗─────┘║
║┌Page─║ Share issue                                                        [X] ║─────┐║
║│     ║ INC-2041 · Outlook not receiving external mail                         ║     │║
║│     ╠════════════════════════════════════════════════════════════════════════╣     │║
║│     ║ Invite people                                                          ║     │║
║│     ║ [ [Markus ×] [Lara ×]  Name or email…                                ] ║     │║
║│     ║                                                                        ║     │║
║│     ║   ┌──────────────────────────────────────────────────────────────────┐ ║     │║
║│     ║   │ [SK] Sina Köhler            sina.koehler@acme.com                │ ║     │║
║│     ║   │ [TR] Tomás Rivera           tomas.rivera@acme.com                │ ║     │║
║│     ║   └──────────────────────────────────────────────────────────────────┘ ║     │║
║│     ║                                                                        ║     │║
║│     ║ Already shared (1)                                                     ║     │║
║│     ║   [MS] Markus Schmidt    markus.schmidt@acme.com           Reader      ║     │║
║│     ║                                                                        ║     │║
║│     ║ ⛓ https://portal.kleenestar.io/i/INC-2041             [Copy]          ║     │║
║│     ╠════════════════════════════════════════════════════════════════════════╣     │║
║│     ║                                              [Share (2)] [Cancel]      ║     │║
║│     ╚════════════════════════════════════════════════════════════════════════╝     │║
║└────────────────────────────────────────────────────────────────────────────────────┘║
╚══════════════════════════════════════════════════════════════════════════════════════╝
```

## Sitemap

The sitemap defines the hierarchical structure and navigation paths of the user interface for the customer portal. It ensures a clear organization of the pages, serves as the basis for routing within the portal application, and is structured as follows:

|Path                            |Page                  |Description
|--------------------------------|----------------------|--------------------------------------------------------------
|`/session`                      |Portal Login          |Authentication entry point with password and SSO flows.
|`/`                             |Portal Home           |Greeting, request-type catalog, recent issues of the user.
|`/types/{requestTypeKey}`       |Template Picker       |Modal listing the templates of a request type, plus blank-request escape.
|`/types/{requestTypeKey}/new`   |Create Issue          |The wizard for a blank request of the type: problem, details, visibility.
|`/types/{requestTypeKey}/new/{templateKey}`|Create Issue |The same wizard for a service request or portal template.
|`/mine`                         |My Issues             |Issues the user created or was added to.
|`/org`                          |Organization Issues   |All issues in the user's tenant the active profile permits.
|`/issues/{issueKey}`            |Issue Detail          |Page with description, history, composer, and side panel; `/issues/{issueKey}/preview` is the same content for a dialog.
|`/issues/{issueKey}/share`      |Share Issue           |Modal for inviting additional identities of the same tenant.
|`/issues/{issueKey}/accept`     |Accept Resolution     |Takes the transition marked `portal.accept`. Idempotent on a closed issue.
|`/issues/{issueKey}/reject`     |Reject Resolution     |Takes the transition marked `portal.reject`, with a mandatory reason.
|`/issues/{issueKey}/visibility` |Change Visibility     |Modal for restricting an issue to its participants.
|`/issues/{issueKey}/delete`     |Delete Issue          |Modal for deleting one's own request.
|`/services/{portalKey}`         |Service Portal        |The catalog of one service portal.
|`/services/{portalKey}/knowledge`|Knowledge Base       |The articles of the portal with a search.
|`/services/{portalKey}/knowledge/{articleKey}`|Article |The reading view of an article.
|`/services/{portalKey}/knowledge/{articleKey}/share`|Share article|Tells others about an article.
|`/notifications`                |Notifications         |The notifications of the user.
|`/profile`                      |Profile               |Settings of the user.

## API Interfaces (REST Endpoints)

For programmatic interaction, third-party integration, and automation, **KleeneStar** exposes the portal use cases as a standardized REST API alongside the existing core APIs. The interface adheres to REST principles and uses JSON as the data exchange format. Authentication and authorization are handled by **KleeneStar**, with the same identity, group, and profile semantics that drive the operator WebApp. Standard HTTP status codes indicate the outcome of each request.

The portal is served via the following endpoints:

|Endpoint                                              |HTTP Method       |Description
|------------------------------------------------------|------------------|-----------------------------------------------------------------------------------------------------
|`/api/1/requesttypes`                                 |GET               |Lists the request types visible to the calling identity.
|`/api/1/requesttemplates`                             |GET               |Lists the templates and service requests of a request type.
|`/api/1/requestwizard`                                |POST              |The steps of the request wizard that depend on the answers so far (`part`: `choice`, `details`).
|`/api/1/knowledge`                                    |GET               |Searches the knowledge base of a portal (`portal`, `q`, paging); the entries carry their likes.
|`/api/1/knowledge/like`                               |POST              |Gives or takes back the caller's like on an article (`portal`, `article`); `401` for a visitor.
|`/api/1/knowledge/share`                              |GET, POST         |Tells others about an article (`identities`, `message`, `mail`); `400` with the reason when it reaches nobody.
|`/api/1/knowledge/solutions`                          |POST              |The articles that may solve a `problem`, page by page (`page`). Writes nothing.
|`/api/1/knowledge/article`                            |GET               |The title and the text of an article (`portal`, `article`) for reading it in the dialog; `404` for one the caller finds nowhere.
|`/api/1/issues`                                       |GET, POST         |Lists the issues visible to the calling identity; creates one.
|`/api/1/issues/mine/table`, `/api/1/issues/org/table` |GET               |Rows of *My Issues* and *Organization Issues* with search, WQL and quickfilters.
|`/api/1/issues/{issueKey}`                            |GET               |Retrieves the issue projection - metadata, participants, description, comments, history, attachments.
|`/api/1/issues/{issueKey}/comments`, `…/conversation` |GET, POST         |The thread of an issue; `conversation` also changes and removes comments.
|`/api/1/issues/{issueKey}/share`                      |GET, POST, DELETE |The participants of an issue; adds and revokes shares.
|`/api/1/issues/{issueKey}/watch`                      |GET, POST, DELETE |Subscribes and unsubscribes the calling identity.
|`/api/1/issues/{issueKey}/restrict`                   |GET, POST, DELETE |Restricts an issue to its participants and opens it again.
|`/api/1/issues/{issueKey}/accept`                     |GET, POST         |Accepts a proposed resolution.
|`/api/1/issues/{issueKey}/reject`                     |GET, POST         |Rejects a proposed resolution with a reason.
|`/api/1/issues/{issueKey}/delete`                     |GET, POST         |Deletes one's own request.

Standard error responses include `400 Bad Request` for validation errors (e.g., missing required form fields), `401 Unauthorized` for missing authentication, `403 Forbidden` for insufficient permissions or for cross-tenant share attempts, `404 Not Found` if the issue or request type does not exist or is not visible to the caller, and `409 Conflict` when an action collides with the current issue state (e.g., accepting a resolution that has not been proposed). A successful creation (POST) is acknowledged with `201 Created`; a successful state-changing action without a body returns `204 No Content`.

## Portal Events

The `PortalManager` announces changes as ordinary .NET events of its interface `IPortalManager`. They are raised in the process that made the change; other processes and external systems do not receive them.

The events are:

|Event Name                |Description
|--------------------------|--------------------------------------------------------------------------------
|`IssueCreated`            |A new issue has been submitted from the portal.
|`IssueUpdated`            |The portal-visible projection of an issue changed — state, priority, assignee, or core metadata.
|`IssueCommented`          |A comment was added (carries the visibility flag of the comment).
|`IssueShared`             |One or more identities were added to an issue's shared-with list.
|`IssueUnshared`           |An identity's share access was revoked.
|`IssueWatched`            |An identity subscribed to an issue's notifications.
|`IssueUnwatched`          |An identity unsubscribed from an issue's notifications.
|`IssueResolutionProposed` |The service team proposed a resolution; the requester is asked to confirm.
|`IssueResolutionAccepted` |The requester confirmed the result.
|`IssueResolutionRejected` |The requester said what is still open; the issue went where the workflow leads it.
|`IssueClosed`             |The confirmation of the requester closed the issue.

The event payload includes:
- The unique issue key
- The acting identity (or `system` for automated transitions)
- Timestamp of the action
- A type-specific delta (e.g., the previous and new state for `IssueUpdated`, the affected identities for `IssueShared`)

## Permissions Model

### As implemented (2026-10-22)

**Who acts is the session's caller.** Every use case of `PortalManager` answers for the identity `ISessionManager.GetCurrentIdentityId` names on the call chain — the signed-in user of the request, or a `BeginIdentity` scope. There is no stand-in identity any more (the portal used to act as the seeded administrator, `FallbackIdentityId`): an anonymous caller is offered no request type, sees no issue and changes nothing, and every comment, share, watch and resolution decision is the caller's. Only with nobody acting at all (start-up, background work) does the manager answer as the system.

**The portal has its own access rule** (`PortalManager.IssueAccess`), because the operator side's workspace grants are no answer here: a customer is not given read access to a service desk, yet must see the request they filed in it. The portal therefore reads the objects without the operator-side narrowing and applies, per issue:

**Requests of an archived workspace are read-only.** The portal shows them, but offers no comment, sharing, visibility change or decision (`PortalManager.GetCapabilities`, `IssueThread.ReadOnly`), refuses each with `403`, and leaves the workspace's request types out of the catalog.

|Access         |Who                                                                                     |May
|---------------|----------------------------------------------------------------------------------------|------------------------------------------------
|`Requester`    |The creator of the object.                                                              |Everything: read, comment, share, revoke any share, watch, restrict, accept/reject.
|`Participant`  |An identity the issue was shared with.                                                  |Read, comment, share further, leave (revoke their own share), watch.
|`Organization` |A member of the requester's tenant, while the workspace serves that tenant, the issue is not restricted, and the security level clears them.|Read, comment, watch.
|`ServiceTeam`  |An operator-side account (no tenant) the operator side lets read the object (grants and clearance).|Read, comment (internal notes too), watch, restrict when it may update the object.
|`None`         |Everybody else.                                                                         |Nothing — the issue is answered as *not found*, so a guessed key discloses nothing.

- **Explicit callers** use their own workspace grants and security clearance when listing workspaces and issues, including calls made by background services. The previous caller is restored after the list is built. Only active accounts with a tenant can list members of their organization.
- **Watching an issue** adds it to *My Issues* only while the viewer can read it. Revoking a share removes access to a restricted issue even when the former participant still watches it.
- **The organization is the requester's tenant**, not every tenant the workspace serves: a service desk serving two customers does not show one customer's requests to the other (it used to — the organization scope listed every issue of every workspace shared with the caller's tenant).
- **Request types** are offered for the workspaces serving the caller's tenant (every one to an operator-side account); a customer cannot file into another service desk, not even by a hand-made request.
- **Restricting an issue to its participants** (`Object.PortalRestricted`) takes it out of the organization scope — for a request about a person. The requester chooses it when submitting (*Visible to: my organization / only me and the people I share it with*) and changes it later on `/issues/{key}/visibility`; the change is recorded in the object's history.
- **Articles of a knowledge base** are read by everybody who sees the portal (see *Knowledge Base* above); they have no access rule per person beyond that and their security level.
- **Internal notes** never reach a customer (see the composer above).
- The **administration** pages and endpoints (workspaces, classes, fields, forms, priorities, statuses, the publish toggles) demand the operator side's class administration on the route's chain (`PortalAdminAuthorization`, `PortalAdminApi.MayAdminister`); they used to answer anybody. The navigation entry is shown to operator-side accounts only (`OperatorCondition`).
- REST: an issue the caller may not see is `404`; an action the caller may not take on an issue they see is `403` (`PortalForbiddenException`); `POST|DELETE /api/1/issues/{key}/restrict` sets the audience.

The `portal_*` permissions below are the concept's target model; they are not evaluated yet — tenancy, participation and the operator-side grants are what decides today.

### Concept

The portal applies the **KleeneStar** permissions model context-specifically. Group memberships and policies are global; their effect on a portal interaction is mediated by the workspace profile attached to the request type's underlying class and by the issue-local sharing record.

A class becomes portal-visible when its declaration carries the `PortalVisible` flag and at least one of its associated forms is marked `PortalTemplate` (or the class itself opts into blank submissions). A user sees a request type when:

1. Their identity belongs to a group whose profile in the request type's workspace grants `portal_request_type_view`, **and**
2. The active tenant of the user matches the request type's tenant assignment.

A user sees an issue when **any** of the following holds:

1. They are the `Requester`, **or**
2. They are listed in `SharedWith`, **or**
3. Their group profile grants `portal_org_issues_view` for the workspace, **and** the issue belongs to their tenant.

The granular permissions specific to the portal are planned, not implemented:

|Permission                       |Description
|---------------------------------|---------------------------------------------------------------------------------
|`portal_request_type_view`       |Allows seeing a request type and its templates in the catalog.
|`portal_issue_create`            |Allows submitting a new issue against a visible request type.
|`portal_issue_view_own`          |Grants access to issues where the user is requester, watcher, or shared-with.
|`portal_org_issues_view`         |Grants access to all issues in the user's tenant within a given workspace.
|`portal_issue_comment`           |Allows posting a comment with `visibility=public`.
|`portal_issue_comment_internal`  |Allows posting a comment with `visibility=internal-team`.
|`portal_issue_share`             |Allows adding identities of the same tenant to an issue's shared-with list.
|`portal_issue_watch`             |Allows subscribing/unsubscribing self to issue notifications.
|`portal_issue_resolution_accept` |Allows accepting or rejecting a proposed resolution. Implicitly held by the requester.

They will be bundled into policies that represent typical end-user roles, planned as well:

|Policy                       |Description                                                          |Included Permissions
|-----------------------------|----------------------------------------------------------------------|-------------------------
|`portal_requester_policy`    |The default end-user role for any tenant member.                      |`portal_request_type_view`, `portal_issue_create`, `portal_issue_view_own`, `portal_issue_comment`, `portal_issue_share`, `portal_issue_watch`, `portal_issue_resolution_accept`
|`portal_org_observer_policy` |Read-only access to all issues in the user's tenant.                 |`portal_request_type_view`, `portal_issue_view_own`, `portal_org_issues_view`, `portal_issue_watch`
|`portal_org_lead_policy`     |Tenant-side leadership: read-all and the ability to comment publicly. |`portal_request_type_view`, `portal_issue_view_own`, `portal_org_issues_view`, `portal_issue_comment`, `portal_issue_share`, `portal_issue_watch`

The internal-team comment permission (`portal_issue_comment_internal`) will intentionally not be part of any portal policy — it is granted to service-team groups via operator-side policies and surfaces in the portal composer only when the calling identity holds it.

## Conclusion

The document "KleeneStar Customer Portal" provides the conceptual foundation for the portal reference implementation. It defines the portal as a constrained, customer-facing projection of the existing **KleeneStar** core data model, the lifecycle of an issue from submission to closure, the request-type catalog with templates, the conversation and resolution-confirmation flows, and the role of `PortalManager` in orchestrating these use cases on top of the existing managers. As a high-level blueprint, it intentionally omits technical detail in several areas. Topics such as notification delivery (e-mail, push, in-app), attachment storage policies, rate-limiting against abusive submissions, and the SLA timer behind the *Expected response* hint are left open and must be defined during implementation. Similarly, internationalization beyond the prototype, accessibility audits, and mobile-specific layout refinements are not covered. Long-running operations such as bulk-import of issues and the audit-trail retention policy that backs portal events are likewise out of scope. The document thus offers a solid conceptual base while leaving critical implementation aspects open. The reference implementation is expected to close these gaps with concrete solutions and validate the practical feasibility of the proposed model.

## Sharing and Organizations

An organization may have a parent (`Organization.ParentId`). Who belongs to a sub-organization belongs to every organization above it (`MembersOf`, `GetOrganizationsOf`); who belongs to an organization may also share with its sub-organizations. A circle is refused, and removing an organization moves its sub-organizations up.

A participant shares a request with accounts, groups and organizations (*Share* on the request).

The same organizations say who approves for their members (head and further responsibilities, `KleeneStar.Core/docs/kleenestar.approval.md`). Mind the other effect when building a tree of units: a common organization at the top lets its members share with each other.

An **organization** (`Organization`, maintained under *Settings → User management → Organizations* by
administrators) is a circle of tenants, groups and single accounts. An account belongs to it when it
is named, when its tenant is, or when one of its groups is.

|Target       |Offered to the sharer               |Reaches
|-------------|------------------------------------|---------
|Account      |own tenant and own organizations    |that account
|Group        |groups the sharer is a member of    |members of the same tenant as the requester or of a common organization
|Organization |organizations the sharer belongs to |everybody who belongs to it, across tenants

Administrators are offered every target. Shares with groups and organizations are
`ObjectAudienceShare` rows; membership is asked whenever the request is read, and security levels
still apply.

## Comments

The conversation of a request is the folded comment dock at the foot of the page, as on an object
(`/api/1/issues/{key}/conversation`, `RestApiObjectComment` in the core). Who sees the request
reads and writes it, only the author edits or deletes a comment, internal notes stay with the
service team, and nothing is pinned.

## The Issue in the Portal

The lists of the portal open an issue in an extra large dialog (`portal-issue-modal`), which shows `/issues/{key}/preview`: the content of the issue page with its properties in a second column. The page `/issues/{key}` carries them in the property pane, in sections as beside an object in KleeneStar: details, people (assignee, requester, watchers) and sharing with its *Share* button.

The *…* menu of the headline holds *Change visibility* and *Delete*. Only the requester deletes a request (`IPortalManager.DeleteIssue`); an issue with sub-objects cannot be deleted (409).
