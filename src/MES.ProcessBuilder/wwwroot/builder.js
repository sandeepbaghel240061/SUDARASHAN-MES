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

document.addEventListener('dragstart', function (event) {
    const element = event.target.closest ? event.target.closest('[data-activity-type]') : null;
    if (element) {
        event.dataTransfer.setData('text/plain', element.dataset.activityType);
        event.dataTransfer.effectAllowed = 'copy';
    }
});
