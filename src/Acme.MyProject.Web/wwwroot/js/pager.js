(function () {
    // tiny DOM builder: el('td', { class: 'x', onclick: fn, text: 'hi' }, child1, 'text child')
    function el(tag, props) {
        var node = document.createElement(tag);
        var p = props || {};
        Object.keys(p).forEach(function (k) {
            var v = p[k];
            if (v === null || v === undefined || v === false) return;
            if (k.indexOf('on') === 0 && typeof v === 'function') {
                node.addEventListener(k.slice(2), v);
            } else if (k === 'text') {
                node.textContent = v;
            } else {
                node.setAttribute(k, v === true ? '' : v);
            }
        });
        for (var i = 2; i < arguments.length; i++) {
            var c = arguments[i];
            if (c === null || c === undefined) continue;
            node.appendChild(typeof c === 'object' ? c : document.createTextNode(String(c)));
        }
        return node;
    }

    function td(v) {
        return el('td', { text: v === null || v === undefined ? '' : String(v) });
    }

    // cfg: url, tbody, pager, colspan, renderRow(item) -> <tr>,
    //      optional: search (input id), extra() -> {name: value}, pageSize, empty
    function createPager(cfg) {
        var tbody = document.getElementById(cfg.tbody);
        var pager = document.getElementById(cfg.pager);
        var search = cfg.search ? document.getElementById(cfg.search) : null;
        var state = { page: 1, request: 0 };

        function message(text) {
            tbody.textContent = '';
            tbody.appendChild(el('tr', null, el('td', { colspan: cfg.colspan, class: 'text-muted', text: text })));
        }

        function renderPager(current, total) {
            pager.textContent = '';
            if (total <= 1) return;
            var pages = [];
            for (var i = 1; i <= total; i++) {
                if (i === 1 || i === total || Math.abs(i - current) <= 2) pages.push(i);
                else if (pages[pages.length - 1] !== '...') pages.push('...');
            }
            pages.forEach(function (p) {
                if (p === '...') {
                    pager.appendChild(el('span', { text: '…' }));
                    return;
                }
                pager.appendChild(el('a', {
                    href: '#',
                    class: p === current ? 'active-bayen' : null,
                    text: p,
                    onclick: function (e) { e.preventDefault(); load(p); }
                }));
            });
        }

        function load(page) {
            state.page = page;
            var mine = ++state.request;

            var params = new URLSearchParams();
            params.set('pagenumber', page);
            params.set('pagesize', cfg.pageSize || 5);
            var extra = cfg.extra ? cfg.extra() : {};
            Object.keys(extra).forEach(function (k) { if (extra[k]) params.set(k, extra[k]); });
            if (search && search.value.trim()) params.set('searchString', search.value.trim());

            message('Loading...');
            fetch(cfg.url + '&' + params.toString(), { headers: { 'X-Requested-With': 'XMLHttpRequest' } })
                .then(function (res) { if (!res.ok) throw new Error(); return res.json(); })
                .then(function (data) {
                    if (mine !== state.request) return;           // a newer request superseded this one
                    if (data.totalPages > 0 && data.pageNumber > data.totalPages) {
                        load(data.totalPages);                     // page past the end: jump to the last one
                        return;
                    }
                    tbody.textContent = '';
                    if (data.items.length === 0) {
                        message(cfg.empty || 'No results');
                    } else {
                        data.items.forEach(function (item) { tbody.appendChild(cfg.renderRow(item)); });
                    }
                    renderPager(data.pageNumber, data.totalPages);
                })
                .catch(function (err) {
                    console.error(err);
                });
        }

        if (search) {
            var timer;
            search.addEventListener('input', function () {
                clearTimeout(timer);
                timer = setTimeout(function () { load(1); }, 300);   // debounce typing
            });
        }

        return { load: load, reload: function () { load(state.page); } };
    }

    window.pagerUi = { el: el, td: td };
    window.createPager = createPager;
})();