window.maydayKanban = {
    currentCardId: 0,
    dotNetRef: null,
    registerDropHandler(dotNetRef) {
        this.dotNetRef = dotNetRef;
    },
    unregisterDropHandler() {
        this.dotNetRef = null;
        this.currentCardId = 0;
    },
    startDrag(event) {
        const sourceElement = event.currentTarget || event.target?.closest?.("[data-card-id]");
        const cardId = sourceElement?.dataset?.cardId;
        this.currentCardId = cardId ? Number(cardId) : 0;

        if (event.dataTransfer && this.currentCardId > 0) {
            event.dataTransfer.setData("text/plain", String(this.currentCardId));
            event.dataTransfer.effectAllowed = "move";
        }
    },
    allowDrop(event) {
        event.preventDefault();
        if (event.dataTransfer) {
            event.dataTransfer.dropEffect = "move";
        }
    },
    async dropToBoard(event, boardId, column) {
        event.preventDefault();

        const transferredValue = event.dataTransfer?.getData("text/plain");
        const cardId = Number(transferredValue || this.currentCardId || 0);
        if (!cardId || !this.dotNetRef) {
            return;
        }

        await this.dotNetRef.invokeMethodAsync("HandleJsDrop", cardId, boardId, column);
        this.endDrag();
    },
    endDrag() {
        this.currentCardId = 0;
    },
    scrollBoardsToEnd() {
        const shell = document.querySelector(".kanban-scroll-shell");
        if (shell) {
            shell.scrollLeft = shell.scrollWidth;
        }
    },
    scrollBoardIntoView(boardName) {
        const shell = document.querySelector(".kanban-scroll-shell");
        if (!shell || !boardName || !window.CSS?.escape) {
            return;
        }

        const board = shell.querySelector(`[data-board-name="${window.CSS.escape(boardName)}"]`);
        if (board) {
            shell.scrollTo({
                left: Math.max(0, board.offsetLeft - 24),
                behavior: "smooth"
            });
        }
    }
};
