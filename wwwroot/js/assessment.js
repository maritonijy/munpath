/* ==========================================================================
   MunPath assessment journey
   One question at a time, section rail, progress meter, local draft and a
   review screen before the final submission. All scoring happens on the server.
   ========================================================================== */
(() => {
  "use strict";

  const form = document.getElementById("assessment-form");
  if (!form) return;

  const steps = Array.from(form.querySelectorAll("[data-step]"));
  const sections = Array.from(form.querySelectorAll("[data-section]"));
  const railButtons = Array.from(form.querySelectorAll("[data-goto-section]"));
  if (steps.length === 0) return;

  const stepSection = steps.map((step) => Number(step.closest("[data-section]")?.dataset.section ?? 0));

  const fill = document.getElementById("assessment-fill");
  const positionLabel = document.getElementById("assessment-position");
  const percentLabel = document.getElementById("assessment-percent");
  const remainingLabel = document.getElementById("assessment-remaining");
  const feedback = document.getElementById("assessment-feedback");
  const errorText = document.getElementById("assessment-inline-error");
  const previousButton = document.getElementById("assessment-prev");
  const nextButton = document.getElementById("assessment-next");
  const skipButton = document.getElementById("assessment-skip");
  const reviewButton = document.getElementById("assessment-review-btn");
  const reviewPanel = document.getElementById("assessment-review");
  const reviewList = document.getElementById("assessment-review-list");
  const reviewStatus = document.getElementById("assessment-review-status");
  const submitButton = document.getElementById("assessment-submit");
  const pauseButton = document.getElementById("assessment-pause");
  const backToQuestions = document.getElementById("assessment-back");
  const dialog = document.getElementById("assessment-dialog");
  const confirmButton = document.getElementById("assessment-confirm");
  const cancelButton = document.getElementById("assessment-cancel");
  const strandHidden = document.getElementById("assessment-strand");
  const resumeBanner = document.querySelector("[data-resume-banner]");
  const resumeClear = document.querySelector("[data-resume-clear]");

  const draftKey = form.dataset.draftKey || "munpath.assessment.v2";
  const totalSteps = steps.length;
  let current = 0;
  let reviewOpen = false;
  let feedbackTimer = 0;

  // ---------------------------------------------------------------- helpers

  function selectedInput(step) {
    return step.querySelector('input[type="radio"]:checked');
  }

  function isAnswered(step) {
    return Boolean(selectedInput(step));
  }

  function answeredCount(list = steps) {
    return list.filter(isAnswered).length;
  }

  function stepsOfSection(sectionIndex) {
    return steps.filter((_, index) => stepSection[index] === sectionIndex);
  }

  function syncStrandHidden() {
    if (!strandHidden) return;
    const checked = form.querySelector('input[name="SHSStrandChoice"]:checked');
    strandHidden.value = checked ? checked.value : "UNSPECIFIED";
  }

  function paintSelection() {
    steps.forEach((step) => {
      step.querySelectorAll(".mp-assess__option").forEach((option) => {
        const input = option.querySelector('input[type="radio"]');
        option.classList.toggle("is-selected", Boolean(input && input.checked));
      });
    });
  }

  function announce(message) {
    if (!feedback) return;
    feedback.textContent = message;
    feedback.hidden = false;
    window.clearTimeout(feedbackTimer);
    feedbackTimer = window.setTimeout(() => {
      feedback.hidden = true;
    }, 4200);
  }

  function clearInlineError() {
    if (!errorText) return;
    errorText.hidden = true;
    errorText.textContent = "";
  }

  // ---------------------------------------------------------------- drawing

  function paintProgress() {
    const done = answeredCount();
    const percent = Math.round((done / totalSteps) * 100);
    const sectionIndex = stepSection[current];
    const sectionSteps = stepsOfSection(sectionIndex);
    const localIndex = sectionSteps.indexOf(steps[current]);
    const sectionDone = answeredCount(sectionSteps);
    const sectionLeft = sectionSteps.length - sectionDone;

    if (fill) fill.style.width = `${percent}%`;
    if (percentLabel) percentLabel.textContent = `${percent}%`;
    if (positionLabel) {
      positionLabel.innerHTML =
        `<b>Section ${sectionIndex + 1} of ${sections.length}</b>` +
        ` · Question ${localIndex + 1} of ${sectionSteps.length}`;
    }
    if (remainingLabel) {
      remainingLabel.textContent = sectionLeft === 0
        ? `Section complete — ${sectionSteps.length} of ${sectionSteps.length} answered`
        : `${sectionLeft} question${sectionLeft === 1 ? "" : "s"} left in this section`;
    }

    const meter = form.querySelector('[role="progressbar"]');
    if (meter) {
      meter.setAttribute("aria-valuenow", String(percent));
      meter.setAttribute("aria-valuetext", `${done} of ${totalSteps} questions answered`);
    }

    railButtons.forEach((button) => {
      const index = Number(button.dataset.gotoSection);
      const list = stepsOfSection(index);
      const doneHere = answeredCount(list);
      button.classList.toggle("is-current", index === sectionIndex);
      button.classList.toggle("is-done", doneHere === list.length && list.length > 0);
      if (index === sectionIndex) button.setAttribute("aria-current", "step");
      else button.removeAttribute("aria-current");
      const counter = button.querySelector("[data-section-count]");
      if (counter) counter.textContent = `${doneHere}/${list.length} answered`;
    });
  }

  function show(index, options = {}) {
    const target = Math.max(0, Math.min(index, totalSteps - 1));
    const previousSection = stepSection[current];
    current = target;
    const sectionIndex = stepSection[current];

    sections.forEach((section, index_) => {
      section.hidden = index_ !== sectionIndex;
    });
    steps.forEach((step, index_) => {
      step.hidden = index_ !== current;
    });

    if (reviewPanel) reviewPanel.hidden = true;
    reviewOpen = false;

    // Mark the stage again now that the review panel is closed.
    const stage = document.getElementById("assessment-stage");
    if (stage) stage.hidden = false;

    if (previousButton) previousButton.disabled = current === 0;
    if (skipButton) skipButton.hidden = sectionIndex !== 0 || Boolean(selectedInput(steps[0]));
    if (nextButton) nextButton.hidden = current === totalSteps - 1;
    if (reviewButton) reviewButton.hidden = current !== totalSteps - 1;

    clearInlineError();
    paintProgress();
    paintSelection();

    if (options.announceSection && sectionIndex !== previousSection) {
      const previousSteps = stepsOfSection(previousSection);
      if (answeredCount(previousSteps) === previousSteps.length) {
        const name = sections[previousSection]?.dataset.title || "Section";
        announce(`${name} complete. ${sections[sectionIndex]?.dataset.title || "Next section"} is next.`);
      }
    }

    if (options.focus !== false) {
      const prompt = steps[current].querySelector("[data-prompt]");
      if (prompt) window.requestAnimationFrame(() => prompt.focus({ preventScroll: true }));
      steps[current].scrollIntoView({ block: "nearest", behavior: options.instant ? "auto" : "smooth" });
    }

    saveDraft();
  }

  // ----------------------------------------------------------------- draft

  function collectAnswers() {
    const answers = {};
    form.querySelectorAll('input[type="radio"]:checked').forEach((input) => {
      answers[input.name] = input.value;
    });
    return answers;
  }

  let saveTimer = 0;
  function saveDraft() {
    window.clearTimeout(saveTimer);
    saveTimer = window.setTimeout(() => {
      const answers = collectAnswers();
      // Nothing to resume yet, so do not create an empty draft.
      if (Object.keys(answers).length === 0) return;
      try {
        window.localStorage.setItem(draftKey, JSON.stringify({
          version: 2,
          index: current,
          answers,
          savedAt: new Date().toISOString()
        }));
      } catch {
        /* storage can be full or blocked; the assessment still works without a draft */
      }
    }, 180);
  }

  function clearDraft() {
    try {
      window.localStorage.removeItem(draftKey);
    } catch {
      /* ignore */
    }
  }

  function readDraft() {
    try {
      const raw = window.localStorage.getItem(draftKey);
      if (!raw) return null;
      const data = JSON.parse(raw);
      if (!data || data.version !== 2 || typeof data.answers !== "object") return null;
      // An empty draft is not something to resume.
      if (Object.keys(data.answers).length === 0) return null;
      return data;
    } catch {
      return null;
    }
  }

  function applyDraft(data) {
    const answers = data.answers || {};
    Object.entries(answers).forEach(([name, value]) => {
      const inputs = form.querySelectorAll(`input[name="${window.CSS.escape(name)}"]`);
      inputs.forEach((input) => {
        if (input.value === String(value)) input.checked = true;
      });
    });
    syncStrandHidden();
    paintSelection();
  }

  // ---------------------------------------------------------------- review

  function buildReview() {
    if (!reviewList) return;
    reviewList.innerHTML = "";
    let missing = 0;

    sections.forEach((section, sectionIndex) => {
      const list = stepsOfSection(sectionIndex);
      const notDone = list.length - answeredCount(list);
      missing += notDone;

      const item = document.createElement("li");
      item.className = "mp-assess__reviewitem" + (notDone > 0 ? " is-missing" : "");

      const copy = document.createElement("span");
      copy.className = "mp-assess__reviewcopy";
      const title = document.createElement("b");
      title.textContent = `${sectionIndex + 1}. ${section.dataset.title || "Section"}`;
      const detail = document.createElement("small");
      detail.textContent = notDone === 0
        ? `${list.length} of ${list.length} answered`
        : `${notDone} of ${list.length} still unanswered`;
      copy.append(title, detail);

      const button = document.createElement("button");
      button.type = "button";
      button.className = "btn btn-sm btn-outline-primary";
      button.textContent = notDone === 0 ? "Review" : "Answer";
      button.addEventListener("click", () => {
        const first = list.find((step) => !isAnswered(step)) || list[0];
        show(steps.indexOf(first));
      });

      item.append(copy, button);
      reviewList.append(item);
    });

    if (reviewStatus) {
      reviewStatus.textContent = missing === 0
        ? `All ${totalSteps} questions are answered. Check the sections above, then submit.`
        : `${missing} question${missing === 1 ? "" : "s"} still need an answer before you can submit.`;
      reviewStatus.classList.toggle("text-danger", missing > 0);
    }

    if (submitButton) submitButton.disabled = missing > 0;
    return missing;
  }

  function openReview() {
    reviewOpen = true;
    const stage = document.getElementById("assessment-stage");
    if (stage) stage.hidden = true;
    if (reviewPanel) reviewPanel.hidden = false;
    buildReview();
    paintProgress();
    if (reviewPanel) reviewPanel.scrollIntoView({ block: "start", behavior: "smooth" });
    if (reviewStatus) reviewStatus.focus?.({ preventScroll: true });
  }

  // -------------------------------------------------------------- listeners

  form.addEventListener("change", (event) => {
    if (event.target.matches('input[type="radio"]')) {
      syncStrandHidden();
      paintSelection();
      clearInlineError();
      paintProgress();
      saveDraft();
    }
  });

  form.addEventListener("keydown", (event) => {
    if (event.key === "Enter" && event.target.matches('input[type="radio"]')) {
      event.preventDefault();
      if (isAnswered(steps[current]) && current < totalSteps - 1) {
        show(current + 1, { announceSection: true });
      }
    }
  });

  if (previousButton) {
    previousButton.addEventListener("click", () => {
      if (current > 0) show(current - 1);
    });
  }

  if (nextButton) {
    nextButton.addEventListener("click", () => {
      if (!isAnswered(steps[current])) {
        if (errorText) {
          errorText.hidden = false;
          errorText.textContent = "Choose an answer to continue. You can also go back and change an earlier answer.";
        }
        const firstInput = steps[current].querySelector('input[type="radio"]');
        if (firstInput) firstInput.focus();
        return;
      }
      show(current + 1, { announceSection: true });
    });
  }

  if (skipButton) {
    skipButton.addEventListener("click", () => {
      if (strandHidden) strandHidden.value = "UNSPECIFIED";
      steps[0].querySelectorAll('input[type="radio"]').forEach((input) => { input.checked = false; });
      paintSelection();
      show(1, { announceSection: true });
    });
  }

  railButtons.forEach((button) => {
    button.addEventListener("click", () => {
      const index = Number(button.dataset.gotoSection);
      const list = stepsOfSection(index);
      if (list.length === 0) return;
      const target = list.find((step) => !isAnswered(step)) || list[0];
      show(steps.indexOf(target), { announceSection: true });
    });
  });

  if (reviewButton) {
    reviewButton.addEventListener("click", openReview);
  }

  if (backToQuestions) {
    backToQuestions.addEventListener("click", () => {
      const stage = document.getElementById("assessment-stage");
      if (stage) stage.hidden = false;
      if (reviewPanel) reviewPanel.hidden = true;
      reviewOpen = false;
      show(current, { focus: false });
    });
  }

  if (pauseButton) {
    pauseButton.addEventListener("click", () => {
      try {
        window.localStorage.setItem(draftKey, JSON.stringify({
          version: 2,
          index: current,
          answers: collectAnswers(),
          savedAt: new Date().toISOString()
        }));
      } catch {
        /* ignore */
      }
      announce("Progress saved in this browser. You can close the page and continue later.");
    });
  }

  if (submitButton) {
    submitButton.addEventListener("click", () => {
      const missing = buildReview();
      if (missing > 0) return;
      if (dialog && typeof dialog.showModal === "function") {
        dialog.showModal();
      } else {
        form.requestSubmit();
      }
    });
  }

  if (cancelButton) {
    cancelButton.addEventListener("click", () => dialog?.close());
  }

  if (confirmButton) {
    confirmButton.addEventListener("click", () => {
      confirmButton.disabled = true;
      confirmButton.textContent = "Saving your results…";
      clearDraft();
      form.requestSubmit();
    });
  }

  if (dialog) {
    dialog.addEventListener("click", (event) => {
      if (event.target === dialog) dialog.close();
    });
  }

  if (resumeClear) {
    resumeClear.addEventListener("click", () => {
      clearDraft();
      form.reset();
      if (strandHidden) strandHidden.value = "UNSPECIFIED";
      paintSelection();
      paintProgress();
      if (resumeBanner) resumeBanner.hidden = true;
      show(0, { instant: true });
      announce("Started over. Your saved draft has been cleared.");
    });
  }

  // ------------------------------------------------------------------ boot

  const draft = readDraft();
  if (draft) {
    applyDraft(draft);
    if (resumeBanner) {
      const savedAt = draft.savedAt ? new Date(draft.savedAt) : null;
      const stamp = savedAt && !Number.isNaN(savedAt.getTime())
        ? savedAt.toLocaleString(undefined, { month: "short", day: "numeric", hour: "numeric", minute: "2-digit" })
        : "earlier";
      const stampNode = resumeBanner.querySelector("[data-resume-time]");
      if (stampNode) stampNode.textContent = stamp;
      resumeBanner.hidden = false;
    }
  }

  const start = draft && Number.isInteger(draft.index) ? draft.index : 0;
  show(start, { focus: false, instant: true });

  // Re-show the meter once the browser restores scroll position.
  window.addEventListener("pageshow", () => paintProgress());
})();
