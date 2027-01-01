var kleenestar = kleenestar || {};
kleenestar.portal = kleenestar.portal || {};

/**
 * The first step of a new request: shows the articles that may solve the problem while it is
 * written, and holds the wizard until one of two things is true - no article fits, or the requester
 * says that none of them helps (KnowledgeSolutions, /api/1/knowledge/solutions). An article opens in
 * place of the step, with a way back, so nothing that was entered is lost.
 */
kleenestar.portal.KnowledgeSolutionsCtrl = class extends webexpress.webui.Ctrl {
    /** The pause after the last key before the articles are searched, in milliseconds. */
    static DELAY = 400;

    // whether an article fits the problem, whether that is still being found out, and whether one is read
    _found = false;
    _pending = false;
    _reading = false;

    /**
     * Initializes a new instance of the class.
     * @param {HTMLElement} element - The frame of the articles.
     */
    constructor(element) {
        super(element);

        const part = (name) => element.querySelector(`.ks-solutions-${name}`);

        this._form = element.closest("form");
        this._page = element.closest(".wx-wizard-page");
        this._problem = this._form?.querySelector(`[name="${element.dataset.problem}"]`) ?? null;
        this._status = part("status");
        this._frame = part("found");
        this._list = part("list");
        this._pagerElement = part("pager");
        this._check = part("unsolved");
        this._article = part("article");
        this._back = part("back");
        this._title = part("title");
        this._updated = part("updated");
        this._content = part("content");

        if (!this._problem) {
            return;
        }

        this._problem.addEventListener("input", () => this._problemChanged());
        this._check.addEventListener("change", () => this._lock());
        this._back.addEventListener("click", () => this._close());
        element.addEventListener("click", (event) => this._follow(event));
        element.addEventListener(webexpress.webui.Event.CHANGE_PAGE_EVENT, (event) => this._load(event.detail.page));
        element.addEventListener("keydown", (event) => {
            // the confirmation stands in the form of the request, which Enter would send
            if (event.key === "Enter" && event.target.tagName === "INPUT") {
                event.preventDefault();
            }
        });

        // the wizard builds its buttons after this control and sets their state on every change
        this._observer = new MutationObserver(() => this._lock());
        this._observer.observe(this._form, { subtree: true, childList: true, attributes: true, attributeFilter: ["disabled", "style"] });

        if (this._text) {
            this._problemChanged();
        }
        this._lock();
    }

    /**
     * Gets what the requester wrote.
     * @returns {string} The problem, without the blanks around it.
     */
    get _text() {
        return this._problem.value.trim();
    }

    /**
     * Searches again for another problem, as soon as nobody types any more. What was said about the
     * articles of the former one does not hold any longer.
     */
    _problemChanged() {
        this._pending = true;
        this._check.checked = false;
        this._lock();

        clearTimeout(this._timer);
        this._timer = setTimeout(() => this._load(0), this.constructor.DELAY);
    }

    /**
     * Asks for a page of the articles and shows it.
     * @param {number} page - The page, counted from zero.
     * @returns {Promise<void>} Resolves when the articles are shown.
     */
    async _load(page) {
        clearTimeout(this._timer);
        this._request?.abort();

        if (!this._text) {
            this._show(null);
            return;
        }

        const request = this._request = new AbortController();

        if (this._pending) {
            this._status.textContent = this._element.dataset.searching || "";
        }

        const result = await webexpress.webui.Transport.request(this._element.dataset.uri, {
            method: "POST",
            headers: { "Content-Type": "application/json; charset=utf-8", "Accept": "application/json" },
            body: JSON.stringify({ problem: this._text, page }),
            signal: request.signal,
            report: false
        });

        if (!request.signal.aborted) {
            // a search that fails keeps nobody from making a request
            this._show(result.ok ? result.data : null);
        }
    }

    /**
     * Shows a page of the articles.
     * @param {Object|null} answer - The answer of the endpoint; null shows none.
     */
    _show(answer) {
        this._pending = false;
        this._found = answer?.items?.length > 0;
        this._status.textContent = answer?.status || "";

        this._list.replaceChildren(...(answer?.items || []).map((article) => {
            const entry = document.createElement("li");
            const link = document.createElement("a");
            const excerpt = document.createElement("div");

            entry.className = "ks-article-entry";
            link.textContent = article.title;
            webexpress.webui.Url.link(link, article.uri);
            excerpt.className = "ks-article-excerpt";
            excerpt.textContent = article.excerpt;
            entry.append(link, excerpt);

            return entry;
        }));

        const pages = answer?.pages || 1;
        this._pagerElement.hidden = pages < 2;
        webexpress.webui.Controller.getInstanceByElement(this._pagerElement)?.updateState(answer?.page || 0, pages);

        this._arrange();
    }

    /**
     * Opens an article in place of the step. A link that leads elsewhere opens a new tab, because
     * it would take the page away together with what was entered.
     * @param {MouseEvent} event - The click.
     */
    _follow(event) {
        const link = event.target.closest?.("a[href]");

        if (!link || event.defaultPrevented || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey
            || link.getAttribute("href").startsWith("#")) {
            return;
        }

        // the server writes the address it is known by, which need not be the one it was opened under
        const target = new URL(link.href, window.location.href);
        const own = [window.location.origin, new URL(this._element.dataset.articleUri, window.location.href).origin];
        const article = own.includes(target.origin)
            ? target.pathname.match(/\/services\/([^/]+)\/knowledge\/([^/]+)\/?$/)
            : null;

        if (!article) {
            link.target = "_blank";
            link.rel = "noopener";
            return;
        }

        event.preventDefault();
        this._opener = this._list.contains(link) ? link : this._opener;
        this._read(article[1], article[2]);
    }

    /**
     * Shows the text of an article.
     * @param {string} portal - The key of the portal as it stands in the address.
     * @param {string} article - The key of the article as it stands in the address.
     * @returns {Promise<void>} Resolves when the article is shown.
     */
    async _read(portal, article) {
        const uri = this._element.dataset.articleUri;

        this._reader?.abort();
        const reader = this._reader = new AbortController();
        const result = await webexpress.webui.Transport.request(`${uri}?portal=${portal}&article=${article}`, {
            headers: { "Accept": "application/json" },
            signal: reader.signal,
            report: false
        });

        if (reader.signal.aborted) {
            return;
        }

        this._title.textContent = result.ok ? result.data.title : this._element.dataset.failed || "";
        this._updated.textContent = result.ok ? result.data.updated : "";
        this._content.replaceChildren();

        if (result.ok && result.data.content) {
            // the reading view of the framework; it takes the stored document as its text
            const view = document.createElement("div");
            view.className = "wx-webui-content";
            view.dataset.base64 = "true";
            view.textContent = btoa(Array.from(new TextEncoder().encode(result.data.content), (x) => String.fromCharCode(x)).join(""));
            this._content.appendChild(view);
        }

        this._reading = true;
        this._arrange();
        this._back.focus();
    }

    /**
     * Returns from an article to the step, to the entry it was opened from.
     */
    _close() {
        this._reading = false;
        this._arrange();
        (this._opener?.isConnected ? this._opener : this._problem).focus();
    }

    /**
     * Shows either the step or the article that is read.
     */
    _arrange() {
        // the question stands beside this control, in a row of its own
        let row = this._problem;
        while (row.parentElement && !row.parentElement.contains(this._element)) {
            row = row.parentElement;
        }

        row.hidden = this._reading;
        this._status.hidden = this._reading;
        this._frame.hidden = this._reading || !this._found;
        this._article.hidden = !this._reading;
        this._lock();
    }

    /**
     * Locks the button to the next step while this one is not answered. The wizard shares the
     * button with its other steps, so it is given back as soon as another one is shown.
     */
    _lock() {
        const next = this._form.querySelector(".wx-restwizard-next");

        if (!next) {
            return;
        }

        const shown = this._page?.style.display !== "none";
        const answered = this._text && !this._pending && !this._reading && (!this._found || this._check.checked);

        if (shown && !answered) {
            this._locked = true;
            if (!next.disabled) {
                next.disabled = true;
            }
        } else if (this._locked) {
            this._locked = false;
            next.disabled = false;
        }
    }

    /**
     * Ends the search and gives the button back.
     */
    destroy() {
        clearTimeout(this._timer);
        this._request?.abort();
        this._reader?.abort();
        this._observer?.disconnect();
        super.destroy();
    }
};

webexpress.webui.Controller.registerClass("wx-kleenestar-portal-solutions", kleenestar.portal.KnowledgeSolutionsCtrl);
