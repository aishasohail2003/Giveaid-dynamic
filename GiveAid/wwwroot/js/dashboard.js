/* ==========================================================================
   Give-AID Dashboard Interactions & Theme-Aware Chart Helpers
   ========================================================================== */
(function () {
    "use strict";

    // ---------- Mobile Admin Sidebar Drawer ----------
    var sidebar = document.getElementById("sidebar");
    var backdrop = document.getElementById("sidebarBackdrop");
    var openBtn = document.querySelector("[data-sidebar-toggle]");
    var closeBtn = document.querySelector("[data-sidebar-close]");

    function setSidebar(open) {
        if (!sidebar) return;
        sidebar.classList.toggle("open", open);
        if (backdrop) backdrop.classList.toggle("show", open);
        document.body.style.overflow = open ? "hidden" : "";
    }

    if (openBtn) {
        openBtn.addEventListener("click", function () {
            setSidebar(!sidebar.classList.contains("open"));
        });
    }
    if (closeBtn) {
        closeBtn.addEventListener("click", function () {
            setSidebar(false);
        });
    }
    if (backdrop) {
        backdrop.addEventListener("click", function () {
            setSidebar(false);
        });
    }
    window.addEventListener("resize", function () {
        if (window.innerWidth >= 992 && sidebar && sidebar.classList.contains("open")) {
            setSidebar(false);
        }
    });

    // ---------- Chart.js Theme Synchronization ----------
    var registeredCharts = [];

    function readThemePalette() {
        var styles = getComputedStyle(document.documentElement);
        var isDark = document.documentElement.getAttribute("data-theme") === "dark";
        return {
            isDark: isDark,
            text: (styles.getPropertyValue("--chart-text") || (isDark ? "#cbb9ae" : "#6d6067")).trim(),
            grid: (styles.getPropertyValue("--chart-grid") || (isDark ? "rgba(248,244,238,0.1)" : "rgba(109,27,49,0.08)")).trim(),
            tooltipBg: (styles.getPropertyValue("--chart-tooltip-bg") || (isDark ? "#180c11" : "#2b0914")).trim(),
            tooltipText: (styles.getPropertyValue("--chart-tooltip-text") || "#f8f4ee").trim(),
            burgundy: isDark ? "#c95b78" : "#6d1b31",
            burgundyFill: isDark ? "rgba(201, 91, 120, 0.22)" : "rgba(109, 27, 49, 0.14)",
            gold: "#c6a15b",
            palette: isDark
                ? ["#c95b78", "#d4af6a", "#8e4d63", "#5aa47c", "#b87a56", "#7a89b8"]
                : ["#6d1b31", "#b28a48", "#8f3550", "#3f6b53", "#a15838", "#4d5c78"]
        };
    }

    function applyPaletteToChart(entry) {
        var p = readThemePalette();
        var chart = entry.chart;
        if (!chart) return;

        if (chart.options.plugins && chart.options.plugins.legend && chart.options.plugins.legend.labels) {
            chart.options.plugins.legend.labels.color = p.text;
        }
        if (chart.options.plugins && chart.options.plugins.tooltip) {
            chart.options.plugins.tooltip.backgroundColor = p.tooltipBg;
            chart.options.plugins.tooltip.titleColor = p.tooltipText;
            chart.options.plugins.tooltip.bodyColor = p.tooltipText;
        }
        if (chart.options.scales) {
            Object.keys(chart.options.scales).forEach(function (axisKey) {
                var axis = chart.options.scales[axisKey];
                if (axis.ticks) axis.ticks.color = p.text;
                if (axis.grid) axis.grid.color = p.grid;
            });
        }
        if (typeof entry.onThemeUpdate === "function") {
            entry.onThemeUpdate(chart, p);
        }
        chart.update("none");
    }

    window.GiveAidDashboard = {
        getPalette: readThemePalette,
        registerChart: function (chart, onThemeUpdate) {
            if (!chart) return;
            var entry = { chart: chart, onThemeUpdate: onThemeUpdate };
            registeredCharts.push(entry);
            applyPaletteToChart(entry);
        }
    };

    window.addEventListener("giveaid:themechange", function () {
        registeredCharts.forEach(applyPaletteToChart);
    });

    // ---------- Donor Dashboard Section Pill Highlight ----------
    var subnavLinks = document.querySelectorAll(".dash-subnav-link");
    if (subnavLinks.length > 0) {
        subnavLinks.forEach(function (link) {
            link.addEventListener("click", function () {
                subnavLinks.forEach(function (other) { other.classList.remove("active"); });
                link.classList.add("active");
            });
        });
    }
})();
