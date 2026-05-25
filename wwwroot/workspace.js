window.workspaceDrag = (() => {
  let current = null;
  let rafId = 0;
  const options = {
    snap: true,
    gridSize: 20
  };

  function clamp(value, min, max = Number.POSITIVE_INFINITY) {
    if (value < min) return min;
    if (value > max) return max;
    return value;
  }

  function snap(value) {
    if (!options.snap) return value;
    return Math.round(value / options.gridSize) * options.gridSize;
  }

  function getNumericStyle(el, prop, fallback) {
    const raw = parseFloat(el.style[prop]);
    return Number.isFinite(raw) ? raw : fallback;
  }

  function applyFrame() {
    rafId = 0;
    if (!current) return;

    const widget = current.widget;
    if (current.mode === 'drag') {
      widget.style.left = `${current.left}px`;
      widget.style.top = `${current.top}px`;
    } else {
      widget.style.width = `${current.width}px`;
      widget.style.minHeight = `${current.height}px`;
    }
  }

  function queueFrame() {
    if (!rafId) {
      rafId = requestAnimationFrame(applyFrame);
    }
  }

  function onPointerMove(event) {
    if (!current) return;

    if (current.mode === 'drag') {
      if (current.isFloating) {
        const maxLeft = Math.max(8, window.innerWidth - current.widget.offsetWidth - 8);
        const maxTop = Math.max(8, window.innerHeight - 56);
        current.left = clamp(event.clientX - current.offsetX, 8, maxLeft);
        current.top = clamp(event.clientY - current.offsetY, 8, maxTop);
      } else {
        const canvasRect = current.canvas.getBoundingClientRect();
        let left = clamp(event.clientX - canvasRect.left + current.canvas.scrollLeft - current.offsetX, 16);
        let top = clamp(event.clientY - canvasRect.top + current.canvas.scrollTop - current.offsetY, 16);
        current.left = snap(left);
        current.top = snap(top);
      }
    } else {
      const minWidth = current.isFloating ? 280 : 260;
      const minHeight = current.isFloating ? 190 : 180;
      const maxWidth = current.isFloating ? Math.max(minWidth, window.innerWidth - current.left - 8) : Number.POSITIVE_INFINITY;
      const maxHeight = current.isFloating ? Math.max(minHeight, window.innerHeight - current.top - 8) : Number.POSITIVE_INFINITY;
      const width = Math.max(minWidth, Math.round(current.startWidth + (event.clientX - current.startX)));
      const height = Math.max(minHeight, Math.round(current.startHeight + (event.clientY - current.startY)));
      current.width = current.isFloating
        ? clamp(width, minWidth, maxWidth)
        : (options.snap ? Math.max(minWidth, snap(width)) : width);
      current.height = current.isFloating
        ? clamp(height, minHeight, maxHeight)
        : (options.snap ? Math.max(minHeight, snap(height)) : height);
    }

    queueFrame();
  }

  async function finishPointer() {
    if (!current) return;

    const finished = current;
    current = null;

    document.body.classList.remove('widget-dragging');
    finished.widget.classList.remove('dragging-live');

    if (rafId) {
      cancelAnimationFrame(rafId);
      rafId = 0;
    }

    const left = Math.round(getNumericStyle(finished.widget, 'left', finished.left));
    const top = Math.round(getNumericStyle(finished.widget, 'top', finished.top));
    const width = Math.round(getNumericStyle(finished.widget, 'width', finished.width));
    const minHeight = Math.round(getNumericStyle(finished.widget, 'minHeight', finished.height));

    if (finished.dotNetRef) {
      try {
        const method = finished.isFloating ? 'UpdateFloatingWidgetRect' : 'UpdateWidgetRect';
        await finished.dotNetRef.invokeMethodAsync(method, finished.widgetId, left, top, width, minHeight);
      } catch (e) {
        console.error(e);
      }
    }
  }

  document.addEventListener('pointermove', onPointerMove, { passive: true });
  document.addEventListener('pointerup', finishPointer);
  document.addEventListener('pointercancel', finishPointer);

  function begin(event, mode, dotNetRef) {
    const target = event.target;
    const widget = target.closest('.widget-card');
    const isFloating = widget?.dataset.floating === 'true';
    const canvas = isFloating ? null : target.closest('.canvas');
    if (!widget || (!canvas && !isFloating)) return;
    if (widget.dataset.locked === 'true') return;

    const widgetRect = widget.getBoundingClientRect();
    const widgetId = widget.dataset.widgetId;

    current = {
      mode,
      widget,
      canvas,
      isFloating,
      widgetId,
      dotNetRef,
      left: getNumericStyle(widget, 'left', isFloating ? widgetRect.left : widget.offsetLeft),
      top: getNumericStyle(widget, 'top', isFloating ? widgetRect.top : widget.offsetTop),
      width: getNumericStyle(widget, 'width', widget.offsetWidth),
      height: getNumericStyle(widget, 'minHeight', widget.offsetHeight),
      startWidth: widget.offsetWidth,
      startHeight: widget.offsetHeight,
      startX: event.clientX,
      startY: event.clientY,
      offsetX: event.clientX - widgetRect.left,
      offsetY: event.clientY - widgetRect.top
    };

    document.body.classList.add('widget-dragging');
    widget.classList.add('dragging-live');
    widget.style.zIndex = '3000';

    queueMicrotask(async () => {
      if (dotNetRef && widgetId) {
        try {
          await dotNetRef.invokeMethodAsync('BringToFrontFromJs', widgetId);
        } catch (e) {
          console.error(e);
        }
      }
    });
  }

  function attachDragBehavior(root, dotNetRef) {
    if (!root || root.dataset.dragInit === '1') return;
    root.dataset.dragInit = '1';

    root.addEventListener('pointerdown', (event) => {
      const header = event.target.closest('.drag-handle');
      const resize = event.target.closest('.resize-handle');
      if (!header && !resize) return;

      if (event.button !== 0) return;
      event.preventDefault();
      event.stopPropagation();
      begin(event, resize ? 'resize' : 'drag', dotNetRef);
    });
  }

  return {
    init(root, dotNetRef) {
      attachDragBehavior(root, dotNetRef);
    },
    setOptions(nextOptions) {
      if (!nextOptions) return;
      options.snap = !!nextOptions.snap;
      options.gridSize = Math.max(4, Number(nextOptions.gridSize) || 20);
    }
  };
})();

window.workspaceStorage = {
  load(key) {
    try {
      const raw = window.localStorage.getItem(key);
      return raw ? JSON.parse(raw) : null;
    } catch (error) {
      console.error(error);
      return null;
    }
  },
  save(key, snapshot) {
    window.localStorage.setItem(key, JSON.stringify(snapshot));
  },
  clear(key) {
    window.localStorage.removeItem(key);
  }
};


window.workspaceKanban = (() => {
  const states = new WeakMap();

  function cleanup(state) {
    if (!state) return;
    state.draggedTaskId = null;
    if (state.draggedCard) {
      state.draggedCard.classList.remove('is-being-dragged');
      state.draggedCard = null;
    }
  }

  function getState(root, dotNetRef) {
    let state = states.get(root);
    if (!state) {
      state = { dotNetRef, draggedTaskId: null, dragTargetId: null, draggedCard: null };
      states.set(root, state);
    } else {
      state.dotNetRef = dotNetRef;
    }
    return state;
  }

  return {
    init(root, dotNetRef) {
      if (!root) return;
      const state = getState(root, dotNetRef);
      if (root.dataset.kanbanInit === '1') return;
      root.dataset.kanbanInit = '1';

      root.addEventListener('dragstart', async (event) => {
        const card = event.target.closest('.kanban-task-card');
        if (!card) return;
        const taskId = card.dataset.taskId;
        if (!taskId) return;

        state.draggedTaskId = taskId;
        state.draggedCard = card;
        card.classList.add('is-being-dragged');

        if (event.dataTransfer) {
          try {
            event.dataTransfer.effectAllowed = 'move';
            event.dataTransfer.setData('text/plain', taskId);
          } catch (e) {
            console.error(e);
          }
        }

        try {
          await state.dotNetRef?.invokeMethodAsync('BeginKanbanDragFromJs', taskId);
        } catch (e) {
          console.error(e);
        }
      });

      root.addEventListener('dragover', async (event) => {
        const column = event.target.closest('.kanban-column');
        if (!column || !state.draggedTaskId) return;
        event.preventDefault();
        if (event.dataTransfer) event.dataTransfer.dropEffect = 'move';
        const columnId = column.dataset.columnId;
        if (columnId && state.dragTargetId !== columnId) {
          state.dragTargetId = columnId;
          try {
            await state.dotNetRef?.invokeMethodAsync('SetKanbanDragTargetFromJs', columnId);
          } catch (e) {
            console.error(e);
          }
        }
      });

      root.addEventListener('drop', async (event) => {
        const column = event.target.closest('.kanban-column');
        if (!column || !state.draggedTaskId) return;
        event.preventDefault();
        const targetId = column.dataset.columnId;
        const taskId = state.draggedTaskId;
        cleanup(state);
        state.dragTargetId = null;
        try {
          await state.dotNetRef?.invokeMethodAsync('HandleKanbanDropFromJs', taskId, targetId);
        } catch (e) {
          console.error(e);
        }
      });

      root.addEventListener('dragend', async () => {
        cleanup(state);
        state.dragTargetId = null;
        try {
          await state.dotNetRef?.invokeMethodAsync('EndKanbanDragFromJs');
        } catch (e) {
          console.error(e);
        }
      });

      root.addEventListener('dragleave', async (event) => {
        const column = event.target.closest('.kanban-column');
        if (!column || !state.draggedTaskId) return;
        const related = event.relatedTarget;
        if (related && column.contains(related)) return;
        if (state.dragTargetId === column.dataset.columnId) {
          state.dragTargetId = null;
          try {
            await state.dotNetRef?.invokeMethodAsync('SetKanbanDragTargetFromJs', null);
          } catch (e) {
            console.error(e);
          }
        }
      });
    }
  };
})();


window.workspaceNotifications = {
  async notifyTimerComplete(payload) {
    if (!("Notification" in window)) return false;

    try {
      let permission = Notification.permission;
      if (permission === 'default') {
        permission = await Notification.requestPermission();
      }

      if (permission !== 'granted') return false;

      const title = payload?.title || 'Таймер завершён';
      const body = payload?.body || '';
      const notification = new Notification(title, {
        body,
        tag: 'zeno-focus-timer',
        renotify: true,
        silent: false
      });

      notification.onclick = () => {
        try { window.focus(); } catch (e) { console.error(e); }
        notification.close();
      };

      window.setTimeout(() => {
        try { notification.close(); } catch (e) { console.error(e); }
      }, 7000);

      return true;
    } catch (error) {
      console.error(error);
      return false;
    }
  }
};

window.workspaceNotes = (() => {
  const savedSelections = new Map();
  const trackedEditors = new WeakSet();

  function getEditor(id) {
    return id ? document.getElementById(id) : null;
  }

  function toLightMarkerColor(color) {
    const probe = document.createElement('span');
    probe.style.color = color;
    probe.style.display = 'none';
    document.body.appendChild(probe);
    const resolved = getComputedStyle(probe).color;
    probe.remove();

    const match = resolved.match(/rgba?\((\d+),\s*(\d+),\s*(\d+)/i);
    if (!match) return color || '#e8f2ff';

    const mix = (channel) => Math.round(Number(channel) * 0.14 + 255 * 0.86);
    return `rgb(${mix(match[1])}, ${mix(match[2])}, ${mix(match[3])})`;
  }

  function resolveValue(editor, value) {
    if (value !== '__accent__') return value;
    const accent = getComputedStyle(editor).getPropertyValue('--workspace-accent').trim();
    return toLightMarkerColor(accent || '#3D8CFF');
  }

  function getSelectionRangeInside(editor) {
    const selection = window.getSelection();
    if (!selection || selection.rangeCount === 0) return null;
    const range = selection.getRangeAt(0);
    const startNode = range.startContainer;
    const endNode = range.endContainer;
    if (!editor.contains(startNode) || !editor.contains(endNode)) return null;
    return range;
  }

  function saveSelection(editor) {
    const range = getSelectionRangeInside(editor);
    if (!range) return;
    savedSelections.set(editor.id, range.cloneRange());
  }

  function restoreSelection(editor) {
    const selection = window.getSelection();
    const range = savedSelections.get(editor.id);
    if (!selection || !range) return false;

    try {
      selection.removeAllRanges();
      selection.addRange(range);
      return true;
    } catch (e) {
      console.error(e);
      return false;
    }
  }

  function ensureTracking(editor) {
    if (!editor || trackedEditors.has(editor)) return;
    trackedEditors.add(editor);

    const saveIfActive = () => saveSelection(editor);
    editor.addEventListener('mouseup', saveIfActive);
    editor.addEventListener('keyup', saveIfActive);
    editor.addEventListener('input', saveIfActive);
    editor.addEventListener('focus', saveIfActive);
    editor.addEventListener('blur', saveIfActive);
  }

  function normalizeEditorSelection(editor) {
    editor.focus();
    ensureTracking(editor);

    if (!restoreSelection(editor)) {
      const range = document.createRange();
      range.selectNodeContents(editor);
      range.collapse(false);
      const selection = window.getSelection();
      if (selection) {
        selection.removeAllRanges();
        selection.addRange(range);
      }
      saveSelection(editor);
    }
  }

  function clearFormatting(editor) {
    normalizeEditorSelection(editor);

    try {
      document.execCommand('styleWithCSS', false, true);
    } catch (e) {
      console.error(e);
    }

    document.execCommand('removeFormat', false, null);
    document.execCommand('unlink', false, null);

    const selection = window.getSelection();
    if (selection && selection.rangeCount > 0) {
      const anchor = selection.anchorNode?.nodeType === Node.TEXT_NODE ? selection.anchorNode.parentElement : selection.anchorNode;
      if (anchor && editor.contains(anchor)) {
        const heading = anchor.closest('h1, h2, h3, h4, h5, h6');
        if (heading) {
          document.execCommand('formatBlock', false, '<p>');
        }

        const listItem = anchor.closest('li');
        if (listItem) {
          document.execCommand('insertUnorderedList', false, null);
        }
      }
    }

    document.execCommand('hiliteColor', false, 'transparent');
    document.execCommand('backColor', false, 'transparent');
    saveSelection(editor);
  }

  return {
    setHtml(id, html) {
      const editor = getEditor(id);
      if (!editor) return;
      ensureTracking(editor);
      const next = html || '';
      if (editor.innerHTML !== next) {
        editor.innerHTML = next;
      }
    },
    getHtml(id) {
      const editor = getEditor(id);
      return editor ? editor.innerHTML : '';
    },
    getText(id) {
      const editor = getEditor(id);
      return editor ? (editor.innerText || '').trim() : '';
    },
    exec(id, command, value) {
      const editor = getEditor(id);
      if (!editor) return;

      ensureTracking(editor);

      if (command === 'clearFormatting') {
        clearFormatting(editor);
        return;
      }

      normalizeEditorSelection(editor);
      const resolvedValue = resolveValue(editor, value);

      try {
        document.execCommand('styleWithCSS', false, true);
      } catch (e) {
        console.error(e);
      }

      if (command === 'hiliteColor') {
        const selection = window.getSelection();
        if (!selection || selection.rangeCount === 0 || selection.getRangeAt(0).collapsed) {
          return;
        }

        const applied = document.execCommand('hiliteColor', false, resolvedValue);
        if (!applied) {
          document.execCommand('backColor', false, resolvedValue);
        }
        saveSelection(editor);
        return;
      }

      document.execCommand(command, false, resolvedValue ?? null);
      saveSelection(editor);
    }
  };
})();
