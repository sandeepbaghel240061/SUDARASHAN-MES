// Drag and drop of steps on the process canvas. Steps move locally while the pointer is down (connections follow);
// the new position is sent to Blazor when the pointer is released.
window.processCanvas = {
    attach: function (svg, dotNetReference) {
        if (!svg || svg.dataset.attached === '1') {
            return;
        }
        svg.dataset.attached = '1';
        const nodeWidth = parseInt(svg.dataset.nodeWidth, 10);
        const nodeHeight = parseInt(svg.dataset.nodeHeight, 10);
        let drag = null;

        function toSvgPoint(event) {
            const point = svg.createSVGPoint();
            point.x = event.clientX;
            point.y = event.clientY;
            return point.matrixTransform(svg.getScreenCTM().inverse());
        }

        function curve(fromX, fromY, toX, toY) {
            const startX = fromX + nodeWidth;
            const startY = fromY + nodeHeight / 2;
            const endX = toX;
            const endY = toY + nodeHeight / 2;
            const reach = Math.max(40, Math.abs(endX - startX) / 2);
            return 'M ' + startX + ' ' + startY + ' C ' + (startX + reach) + ' ' + startY + ', ' + (endX - reach) + ' ' + endY + ', ' + endX + ' ' + endY;
        }

        function nodePosition(nodeId) {
            const element = svg.querySelector('[data-node-id="' + nodeId + '"]');
            return element ? { x: parseInt(element.dataset.x, 10), y: parseInt(element.dataset.y, 10) } : null;
        }

        function redrawEdgesOf(nodeId) {
            svg.querySelectorAll('[data-from="' + nodeId + '"], [data-to="' + nodeId + '"]').forEach(function (path) {
                const from = nodePosition(path.dataset.from);
                const to = nodePosition(path.dataset.to);
                if (from && to) {
                    path.setAttribute('d', curve(from.x, from.y, to.x, to.y));
                }
            });
        }

        svg.addEventListener('pointerdown', function (event) {
            if (event.button !== 0 || svg.dataset.readonly === '1') {
                return;
            }
            const element = event.target.closest('[data-node-id]');
            if (!element) {
                return;
            }
            const point = toSvgPoint(event);
            drag = {
                element: element,
                id: element.dataset.nodeId,
                startX: point.x,
                startY: point.y,
                originX: parseInt(element.dataset.x, 10),
                originY: parseInt(element.dataset.y, 10),
                moved: false,
            };
            element.setPointerCapture(event.pointerId);
        });

        svg.addEventListener('pointermove', function (event) {
            if (!drag) {
                return;
            }
            const point = toSvgPoint(event);
            const deltaX = point.x - drag.startX;
            const deltaY = point.y - drag.startY;
            if (!drag.moved && Math.abs(deltaX) < 4 && Math.abs(deltaY) < 4) {
                return;
            }
            drag.moved = true;
            const newX = Math.max(0, Math.round((drag.originX + deltaX) / 10) * 10);
            const newY = Math.max(0, Math.round((drag.originY + deltaY) / 10) * 10);
            drag.element.dataset.x = newX;
            drag.element.dataset.y = newY;
            drag.element.setAttribute('transform', 'translate(' + newX + ',' + newY + ')');
            redrawEdgesOf(drag.id);
        });

        // Actions dragged from the toolbox are dropped onto the canvas.
        svg.addEventListener('dragover', function (event) {
            if (svg.dataset.readonly !== '1') {
                event.preventDefault();
            }
        });
        svg.addEventListener('drop', function (event) {
            event.preventDefault();
            const activityType = event.dataTransfer.getData('text/plain');
            if (!activityType || svg.dataset.readonly === '1') {
                return;
            }
            const point = toSvgPoint(event);
            const x = Math.max(0, Math.round((point.x - nodeWidth / 2) / 10) * 10);
            const y = Math.max(0, Math.round((point.y - nodeHeight / 2) / 10) * 10);
            dotNetReference.invokeMethodAsync('ActivityDropped', activityType, x, y);
        });

        svg.addEventListener('pointerup', function () {
            if (!drag) {
                return;
            }
            const finished = drag;
            drag = null;
            if (finished.moved) {
                dotNetReference.invokeMethodAsync('NodeMoved', finished.id, parseInt(finished.element.dataset.x, 10), parseInt(finished.element.dataset.y, 10));
            }
        });
    },

    download: function (fileName, contentType, text) {
        const blob = new Blob([text], { type: contentType });
        const url = URL.createObjectURL(blob);
        const link = document.createElement('a');
        link.href = url;
        link.download = fileName;
        document.body.appendChild(link);
        link.click();
        link.remove();
        URL.revokeObjectURL(url);
    },
};

// A variable dragged from the variable explorer drops its name into a text field (the browser does that for plain text).
document.addEventListener('dragstart', function (event) {
    const variableElement = event.target.closest ? event.target.closest('[data-variable-name]') : null;
    if (variableElement) {
        event.dataTransfer.setData('text/plain', variableElement.dataset.variableName);
        event.dataTransfer.effectAllowed = 'copy';
    }
});

document.addEventListener('dragstart', function (event) {
    const element = event.target.closest ? event.target.closest('[data-activity-type]') : null;
    if (element) {
        event.dataTransfer.setData('text/plain', element.dataset.activityType);
        event.dataTransfer.effectAllowed = 'copy';
    }
});

// Keyboard shortcuts of the designer (ignored while typing in a field, except Ctrl+S).
window.processShortcuts = {
    handler: null,
    register: function (dotNetReference) {
        this.unregister();
        this.handler = function (event) {
            const target = event.target;
            const typing = target && (target.tagName === 'INPUT' || target.tagName === 'TEXTAREA' || target.tagName === 'SELECT' || target.isContentEditable);
            const control = event.ctrlKey || event.metaKey;
            let name = null;
            if (control && event.key.toLowerCase() === 's') name = 'save';
            else if (event.key === 'F4') name = 'properties';
            else if (!typing && control && event.key.toLowerCase() === 'z') name = 'undo';
            else if (!typing && control && event.key.toLowerCase() === 'y') name = 'redo';
            else if (!typing && control && event.key.toLowerCase() === 'c') name = 'copy';
            else if (!typing && control && event.key.toLowerCase() === 'x') name = 'cut';
            else if (!typing && control && event.key.toLowerCase() === 'v') name = 'paste';
            else if (!typing && control && event.key.toLowerCase() === 'd') name = 'duplicate';
            else if (control && event.key.toLowerCase() === 'f') name = 'find';
            else if (!typing && event.key === 'Delete') name = 'delete';
            if (name) {
                event.preventDefault();
                dotNetReference.invokeMethodAsync('ShortcutPressed', name);
            }
        };
        document.addEventListener('keydown', this.handler);
    },
    unregister: function () {
        if (this.handler) {
            document.removeEventListener('keydown', this.handler);
            this.handler = null;
        }
    },
};

window.processCanvas.toggleFullScreen = function () {
    if (document.fullscreenElement) {
        document.exitFullscreen();
    } else {
        document.documentElement.requestFullscreen();
    }
};

// Saves the diagram as a PNG image (styles are copied into the SVG first so the picture looks like the screen).
window.processCanvas.saveImage = function (svg, fileName) {
    const clone = svg.cloneNode(true);
    const originals = svg.querySelectorAll('*');
    const copies = clone.querySelectorAll('*');
    const properties = ['fill', 'stroke', 'stroke-width', 'stroke-dasharray', 'font-size', 'font-weight', 'font-family', 'paint-order'];
    originals.forEach(function (element, index) {
        const computed = getComputedStyle(element);
        let style = '';
        properties.forEach(function (property) {
            style += property + ':' + computed.getPropertyValue(property) + ';';
        });
        copies[index].setAttribute('style', style);
    });
    const width = svg.viewBox.baseVal.width;
    const height = svg.viewBox.baseVal.height;
    clone.setAttribute('width', width);
    clone.setAttribute('height', height);
    clone.setAttribute('xmlns', 'http://www.w3.org/2000/svg');
    const markup = new XMLSerializer().serializeToString(clone);
    const image = new Image();
    image.onload = function () {
        const canvas = document.createElement('canvas');
        canvas.width = width;
        canvas.height = height;
        const context = canvas.getContext('2d');
        context.fillStyle = '#1b1b1b';
        context.fillRect(0, 0, width, height);
        context.drawImage(image, 0, 0);
        canvas.toBlob(function (blob) {
            const url = URL.createObjectURL(blob);
            const link = document.createElement('a');
            link.href = url;
            link.download = fileName;
            document.body.appendChild(link);
            link.click();
            link.remove();
            URL.revokeObjectURL(url);
        });
    };
    image.src = 'data:image/svg+xml;charset=utf-8,' + encodeURIComponent(markup);
};

// Copies text to the clipboard (used by the expression help).
window.processCanvas.copyText = function (text) {
    if (navigator.clipboard) {
        navigator.clipboard.writeText(text);
    }
};

// The overview map: a click on the small drawing scrolls the canvas so that part is in the middle.
window.processCanvas.minimapPosition = function (clientX, clientY, width, height) {
    const small = document.querySelector('.pb-minimap svg');
    const scroller = document.querySelector('.pb-canvas-scroll');
    const canvas = scroller ? scroller.querySelector('svg') : null;
    if (!small || !scroller || !canvas) {
        return [];
    }
    const box = small.getBoundingClientRect();
    const scale = Math.min(box.width / width, box.height / height);
    const offsetX = (box.width - width * scale) / 2;
    const offsetY = (box.height - height * scale) / 2;
    const x = (clientX - box.left - offsetX) / scale;
    const y = (clientY - box.top - offsetY) / scale;
    const zoom = canvas.getBoundingClientRect().width / width;
    scroller.scrollTo({
        left: x * zoom - scroller.clientWidth / 2,
        top: y * zoom - scroller.clientHeight / 2,
        behavior: 'smooth'
    });
    return [x, y];
};

// Opens the diagram in a clean window and prints it (the browser's print dialog also offers "save as PDF").
window.processCanvas.print = function (svg, title) {
    const clone = svg.cloneNode(true);
    const originals = svg.querySelectorAll('*');
    const copies = clone.querySelectorAll('*');
    const properties = ['fill', 'stroke', 'stroke-width', 'stroke-dasharray', 'font-size', 'font-weight', 'font-family'];
    originals.forEach(function (element, index) {
        const computed = getComputedStyle(element);
        let style = '';
        properties.forEach(function (property) {
            style += property + ':' + computed.getPropertyValue(property) + ';';
        });
        copies[index].setAttribute('style', style);
    });
    const viewBox = svg.viewBox.baseVal;
    clone.setAttribute('width', '100%');
    clone.removeAttribute('height');
    clone.setAttribute('viewBox', '0 0 ' + viewBox.width + ' ' + viewBox.height);
    const printWindow = window.open('', '_blank');
    if (!printWindow) {
        return false;
    }
    const safeTitle = String(title).replace(/[<>&]/g, '');
    printWindow.document.write('<html><head><title>' + safeTitle + '</title><style>body{margin:12px;font-family:sans-serif}svg{background:#1b1b1b}@media print{svg{-webkit-print-color-adjust:exact;print-color-adjust:exact}}</style></head><body><h3>' + safeTitle + '</h3>' + new XMLSerializer().serializeToString(clone) + '</body></html>');
    printWindow.document.close();
    printWindow.focus();
    printWindow.print();
    return true;
};

// Resizing of the docked panes: drag the thin edge of a pane.
window.processDock = {
    reference: null,
    register: function (reference) {
        window.processDock.reference = reference;
        if (window.processDock.attached) {
            return;
        }
        window.processDock.attached = true;
        document.addEventListener('mousedown', function (event) {
            const handle = event.target.closest ? event.target.closest('.pb-splitter') : null;
            if (!handle) {
                return;
            }
            event.preventDefault();
            const dock = handle.getAttribute('data-dock');
            const side = handle.getAttribute('data-side');
            const workbench = document.querySelector('[data-workbench]');
            const bounds = workbench.getBoundingClientRect();
            let size = 0;
            const move = function (moveEvent) {
                if (side === 'left') size = moveEvent.clientX - bounds.left;
                else if (side === 'right') size = bounds.right - moveEvent.clientX;
                else size = bounds.bottom - moveEvent.clientY;
                const limits = dock === 'bottom' ? [80, bounds.height - 120] : [160, 640];
                size = Math.round(Math.min(Math.max(size, limits[0]), limits[1]));
                workbench.style.setProperty('--pb-' + dock, size + 'px');
            };
            const up = function () {
                document.removeEventListener('mousemove', move);
                document.removeEventListener('mouseup', up);
                if (size > 0 && window.processDock.reference) {
                    window.processDock.reference.invokeMethodAsync('DockResized', dock, size);
                }
            };
            document.addEventListener('mousemove', move);
            document.addEventListener('mouseup', up);
        });
    },
    attached: false
};
