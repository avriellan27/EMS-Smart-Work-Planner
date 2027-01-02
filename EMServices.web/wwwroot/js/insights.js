(() => {
    const filterForm = document.getElementById("insights-filter-form");
    const loading = document.getElementById("insights-loading");
    const chart = document.getElementById("insights-category-chart");

    if (filterForm && loading) {
        filterForm.addEventListener("submit", (event) => {
            const isExport = event.submitter?.dataset.export === "true";
            const viewField = filterForm.querySelector("input[name='insightsView']") || document.createElement("input");
            viewField.type = "hidden";
            viewField.name = "insightsView";
            viewField.value = chart?.dataset.activeView || "all";
            if (!viewField.parentElement) filterForm.append(viewField);

            loading.textContent = isExport ? "Preparing CSV export…" : "Loading insights…";
            loading.hidden = false;
            filterForm.setAttribute("aria-busy", "true");
            if (event.submitter instanceof HTMLButtonElement) event.submitter.disabled = true;
        });
    }

    document.querySelectorAll(".insights-toggle-form").forEach((form) => {
        form.addEventListener("submit", () => {
            const button = form.querySelector("button[type='submit']");
            if (button) {
                button.disabled = true;
                button.setAttribute("aria-busy", "true");
            }
        });
    });

    if (chart) {
        const circumference = 289.026524;
        const layout = chart.querySelector("[data-chart-layout]");
        const empty = chart.querySelector("[data-chart-empty]");
        const emptyMessage = chart.querySelector("[data-chart-empty-message]");
        const svg = chart.querySelector(".insights-donut");
        const totalLabel = chart.querySelector("[data-chart-total]");
        const caption = chart.querySelector("[data-chart-caption]");
        const textSummary = chart.querySelector("[data-chart-text-summary]");
        const buttons = [...chart.querySelectorAll("[data-insights-view]")];
        const segments = [...chart.querySelectorAll(".insights-donut-segment")];
        const legendItems = [...chart.querySelectorAll("[data-legend-category]")];
        const numberFormat = new Intl.NumberFormat();

        const number = (value) => Number(value) || 0;
        const format = (value) => numberFormat.format(value);
        const percent = (value, total) => total === 0 ? 0 : Math.round((value * 10000) / total) / 100;
        const percentText = (value) => `${new Intl.NumberFormat(undefined, { maximumFractionDigits: 2 }).format(value)}%`;

        const updateChart = (view) => {
            chart.dataset.activeView = view;
            const completedView = view === "completed";
            const total = segments.reduce((sum, segment) => sum + number(segment.dataset[completedView ? "completedUnits" : "units"]), 0);
            let offset = 0;
            const accessibleParts = [];

            buttons.forEach((button) => {
                const selected = button.dataset.insightsView === view;
                button.setAttribute("aria-pressed", String(selected));
                button.classList.toggle("is-selected", selected);
            });

            segments.forEach((segment) => {
                const units = number(segment.dataset[completedView ? "completedUnits" : "units"]);
                const share = percent(units, total);
                const segmentLength = circumference * units / (total || 1);
                const visible = units > 0;
                const label = segment.dataset.chartCategory;
                const details = `${label}: ${format(units)} units, ${percentText(share)}`;
                segment.setAttribute("stroke-dasharray", `${segmentLength} ${circumference}`);
                segment.setAttribute("stroke-dashoffset", String(-offset));
                segment.setAttribute("tabindex", visible ? "0" : "-1");
                segment.setAttribute("aria-hidden", String(!visible));
                segment.setAttribute("aria-label", details);
                segment.dataset.chartTooltip = details;
                segment.querySelector("title").textContent = details;
                offset += segmentLength;
                accessibleParts.push(`${label} ${percentText(share)}`);
            });

            legendItems.forEach((item) => {
                const units = number(item.dataset[completedView ? "completedUnits" : "units"]);
                const completedUnits = number(item.dataset.completedUnits);
                const categoryUnits = number(item.dataset.units);
                const share = percent(units, total);
                const allDetails = item.querySelector("[data-legend-all]");
                const allCompletionDetails = item.querySelector("[data-legend-all-completion]");
                const completedDetails = item.querySelector("[data-legend-completed]");
                const shareLabel = item.querySelector("[data-legend-share]");
                allDetails.hidden = completedView;
                allCompletionDetails.hidden = completedView;
                completedDetails.hidden = !completedView;
                completedDetails.textContent = `${format(completedUnits)} of ${format(categoryUnits)} units · ${format(number(item.dataset.completedTasks))} tasks completed · ${percentText(number(item.dataset.completionRate))}`;
                shareLabel.textContent = percentText(share);
                accessibleParts.push(`${item.dataset.legendCategory} ${percentText(share)}`);
            });

            totalLabel.textContent = format(total);
            caption.textContent = completedView ? "completed units" : "total units";
            svg.setAttribute("aria-label", `${completedView ? "Completed work" : "Work"} by category: ${accessibleParts.slice(0, segments.length).join(", ")}`);
            textSummary.textContent = `${completedView ? "Completed work" : "Work"} category percentages: ${accessibleParts.join(", ")}.`;
            layout.hidden = total === 0;
            empty.hidden = total !== 0;
            emptyMessage.textContent = completedView ? "No completed work in this period." : "No work in this period.";
            chart.querySelector(".insights-chart-tooltip").hidden = true;
        };

        const requestedView = new URLSearchParams(window.location.search).get("insightsView");
        updateChart(requestedView === "completed" ? "completed" : "all");
        buttons.forEach((button) => button.addEventListener("click", () => updateChart(button.dataset.insightsView)));

        const tooltip = chart.querySelector(".insights-chart-tooltip");
        const showTooltip = (segment) => {
            tooltip.textContent = segment.dataset.chartTooltip || "";
            tooltip.hidden = !tooltip.textContent;
        };
        segments.forEach((segment) => {
            segment.addEventListener("pointerenter", () => showTooltip(segment));
            segment.addEventListener("pointerleave", () => { tooltip.hidden = true; });
            segment.addEventListener("focus", () => showTooltip(segment));
            segment.addEventListener("blur", () => { tooltip.hidden = true; });
        });
    }
})();
