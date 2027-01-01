var kleenestar = kleenestar || {};
kleenestar.portal = kleenestar.portal || {};

/**
 * The articles of a knowledge base with a search above them (KnowledgeFeed). The feed of the
 * framework knows no search: it adds page after page. So every search starts a new feed from the
 * template of the page, which takes the place of the former one once its first page has arrived.
 */
kleenestar.portal.KnowledgeFeedCtrl = class extends webexpress.webui.Ctrl {
    /** The pause after the last key before the articles are searched, in milliseconds. */
    static DELAY = 300;

    /**
     * Initializes a new instance of the class.
     * @param {HTMLElement} element - The frame of search and feed.
     */
    constructor(element) {
        super(element);

        this._template = element.querySelector("template");
        this._status = element.querySelector("[role='status']");

        element.addEventListener(webexpress.webui.Event.CHANGE_FILTER_EVENT, (event) => {
            clearTimeout(this._timer);
            this._timer = setTimeout(() => this._load(event.detail.value.trim()), this.constructor.DELAY);
        });

        this._load("");
    }

    /**
     * Starts a feed.
     * @param {string} search - The words to find; none shows every article.
     */
    _load(search) {
        const feed = document.importNode(this._template.content.firstElementChild, true);
        const service = feed.querySelector("wx-service");

        if (search) {
            const uri = new URL(service.getAttribute("base-uri"), document.baseURI);
            uri.searchParams.set("q", search);
            service.setAttribute("base-uri", uri.href);
        }

        feed.addEventListener(webexpress.webui.Event.DATA_ARRIVED_EVENT, (event) => {
            // another search was started in the meantime
            if (this._next !== feed) {
                return;
            }

            // only a search is announced, not the page itself
            if (this._shown) {
                this._shown.remove();
                this._status.textContent = this._element.dataset.found
                    .replace("{0}", webexpress.webapp.pagingOf(event.detail.response).total);
            }

            this._shown = feed;
            this._element.appendChild(feed);
        }, { once: true });

        this._next = feed;
        webexpress.webui.Controller.createInstances(feed);
    }

    /**
     * Ends the search.
     */
    destroy() {
        clearTimeout(this._timer);
        this._next = null;
        super.destroy();
    }
};

webexpress.webui.Controller.registerClass("wx-kleenestar-portal-knowledge", kleenestar.portal.KnowledgeFeedCtrl);
