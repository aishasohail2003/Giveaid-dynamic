/* ==========================================================================
   Give-AID Home Page Enhancements:
   - Animated Impact Counters
   - Campaign Progress Bar Reveal
   - Share Campaign Copy Button
   ========================================================================== */
(function () {
    "use strict";

    var reduceMotion = window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches;

    // ---------- Animated Impact Counters ----------
    var counters = document.querySelectorAll("[data-countup]");
    function animateCounter(el) {
        if (el.dataset.counted === "1") return;
        el.dataset.counted = "1";

        var target = parseInt(el.getAttribute("data-target") || "0", 10);
        var prefix = el.getAttribute("data-prefix") || "";
        if (isNaN(target) || target <= 0 || reduceMotion) {
            el.textContent = prefix + target.toLocaleString();
            return;
        }

        var duration = 1100;
        var startTime = null;

        function step(timestamp) {
            if (!startTime) startTime = timestamp;
            var elapsed = timestamp - startTime;
            var progress = Math.min(elapsed / duration, 1);
            // Smooth ease-out cubic
            var eased = 1 - Math.pow(1 - progress, 3);
            var current = Math.round(eased * target);
            el.textContent = prefix + current.toLocaleString();
            if (progress < 1) {
                requestAnimationFrame(step);
            } else {
                el.textContent = prefix + target.toLocaleString();
            }
        }

        requestAnimationFrame(step);
    }

    if (counters.length > 0) {
        if ("IntersectionObserver" in window && !reduceMotion) {
            var observer = new IntersectionObserver(function (entries) {
                entries.forEach(function (entry) {
                    if (entry.isIntersecting) {
                        animateCounter(entry.target);
                        observer.unobserve(entry.target);
                    }
                });
            }, { threshold: 0.25 });
            counters.forEach(function (el) { observer.observe(el); });
        } else {
            counters.forEach(animateCounter);
        }
    }

    // ---------- Campaign Progress Bar Reveal ----------
    var bars = document.querySelectorAll(".campaign-progress-bar");
    if (bars.length > 0 && "IntersectionObserver" in window && !reduceMotion) {
        bars.forEach(function (bar) {
            bar.style.width = "0%";
        });
        var barObserver = new IntersectionObserver(function (entries) {
            entries.forEach(function (entry) {
                if (entry.isIntersecting) {
                    var bar = entry.target;
                    var pct = bar.getAttribute("data-progress-pct") || "0";
                    requestAnimationFrame(function () {
                        bar.style.width = pct + "%";
                    });
                    barObserver.unobserve(bar);
                }
            });
        }, { threshold: 0.2 });
        bars.forEach(function (bar) { barObserver.observe(bar); });
    }

    // ---------- Campaign Share Options ----------
    if (navigator.share) {
        document.querySelectorAll(".campaign-share-native").forEach(function (el) {
            el.classList.remove("d-none");
        });
    }

    function closeShareDropdown(btn) {
        var dropdown = btn.closest(".dropdown");
        if (!dropdown || !window.bootstrap) return;
        var toggle = dropdown.querySelector('[data-bs-toggle="dropdown"]');
        if (toggle) bootstrap.Dropdown.getOrCreateInstance(toggle).hide();
    }

    document.querySelectorAll(".campaign-share-action").forEach(function (btn) {
        btn.addEventListener("click", function () {
            var action = btn.getAttribute("data-share-action");
            var url = btn.getAttribute("data-share-url") || window.location.href;
            var title = btn.getAttribute("data-share-title") || "Give-AID Campaign";
            var text = "Support this campaign on Give-AID: " + title;

            if (action === "copy") {
                var done = function () {
                    var prev = btn.textContent;
                    btn.textContent = "Copied!";
                    setTimeout(function () {
                        btn.textContent = prev;
                        closeShareDropdown(btn);
                    }, 900);
                };
                if (navigator.clipboard && navigator.clipboard.writeText) {
                    navigator.clipboard.writeText(url).then(done).catch(function () { done(); });
                } else {
                    var tmp = document.createElement("input");
                    tmp.value = url;
                    document.body.appendChild(tmp);
                    tmp.select();
                    try { document.execCommand("copy"); } catch (e) { }
                    document.body.removeChild(tmp);
                    done();
                }
                return;
            }

            if (action === "whatsapp") {
                window.open("https://wa.me/?text=" + encodeURIComponent(text + " " + url), "_blank", "noopener");
                closeShareDropdown(btn);
                return;
            }

            if (action === "facebook") {
                window.open("https://www.facebook.com/sharer/sharer.php?u=" + encodeURIComponent(url), "_blank", "noopener");
                closeShareDropdown(btn);
                return;
            }

            if (action === "x") {
                window.open("https://twitter.com/intent/tweet?text=" + encodeURIComponent(text) + "&url=" + encodeURIComponent(url), "_blank", "noopener");
                closeShareDropdown(btn);
                return;
            }

            if (action === "email") {
                window.location.href = "mailto:?subject=" + encodeURIComponent(title + " - Give-AID")
                    + "&body=" + encodeURIComponent(text + "\n\n" + url);
                closeShareDropdown(btn);
                return;
            }

            if (action === "native" && navigator.share) {
                navigator.share({ title: title, text: text, url: url }).catch(function () { });
                closeShareDropdown(btn);
            }
        });
    });
})();
