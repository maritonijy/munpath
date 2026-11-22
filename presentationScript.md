# MunPath — Presentation Script (Taglish, maikli)

**Paano gamitin:** `[ ]` = action ng presenter, quotes = sinasabi. _(not spoken)_ — Bago mag-present: i-run sa HTTPS profile (`https://localhost:7278`), may ready na verified student account at isang admin account, at may naunang assessment para may laman ang dashboard at history.

---

## 1. Landing Page

[Buksan ang browser at pumunta sa https://localhost:7278.]

"Good morning, sir. Ito po ang MunPath — system namin para sa mga senior high student na pumipili ng program track, at gusto rin naming may gabay sila pagkatapos pumili."

"Ito ang landing page. Public ito, walang login — dito makikita ang problema, ang features, at yung dalawang link: register o login."

[I-scroll pababa ang page.]

"Pag nag-sign in na tayo, magbabago yung navigation bar depende sa role — student o admin. Yun yung unang proof na role-aware ang system, hindi static site."

---

## 2. Register at Email Verification

[Click ang register link sa navigation.]

"Ito ang registration form — name, email, password. May validation: kapag may kulang o mali ang format ng email, may message agad sa tabi ng field, hindi server error."

[Fill up ang form, then click Register.]

"Hindi tayo diretso sa dashboard. May verification code na ipapadala sa email, at hindi usable ang account hangga't hindi naka-enter yung code. Para hindi makagawa ng account gamit ang email na hindi sa kanya."

[Buksan ang email, kunin ang code, i-enter at i-submit.]

"Verified na. Kapag mali ang code, sasabihin naman at pwede ulit — hindi one-shot."

---

## 3. Sign In

[I-enter ang email at password, click Sign In.]

"Pag tama, nagse-set ng authentication cookie at dinadala tayo sa dashboard — role ang nagde-decide kung saan, hindi yung link na clinick."

"Dalawang bagay na hindi visible: kapag mali ang password, generic ang error — hindi sinasabi kung existing yung email, para hindi ma-probe. At yung login, limitado sa 10 attempts every 5 minutes. Babalik tayo dito sa security page ng admin."

---

## 4. Student Dashboard

[Show ang dashboard.]

"Ito ang home base ng student: greeting, quick links sa assessment, history, at evaluation form. Tapos yung recommendation at progress with XP kapag may roadmap na."

"Kapag bagong account, walang laman — intentional. Hindi naghuhula ang system bago may data."

[Click ang take assessment link.]

---

## 5. Assessment Form

"Ito yung core ng system — dito nagiging ranked shortlist ang situation ng student. Mahaba siya, kaya per block natin daanan."

[Point sa first block.]

"Una, strand. Nire-record ito kasama ng result, para alam natin kung saang context galing ang recommendation."

[Scroll sa subjects.]

"Walong subject, 0 to 2 ang score bawat isa. Ito yung academic self-assessment — per subject, hindi isang vague na overall average."

[Set ang scores sa walong subject.]

"Tapos interests at skills: 10 interests at 6 skills, 1 to 5."

[Rate ang lahat.]

"Dito galing ang tunay na signal. Yung subjects, ano kaya niyang gawin. Yung interests at skills, ano gusto niyang gawin at paano siya katrabaho. Kapag grades lang ang basehan, grade sorter lang ang system."

[Scroll sa last block.]

"Panghuli, 16 na scenario items."

[Answer lahat.]

"Technical detail na maganda i-point out: yung 16 na sagot, sina-score sa browser at ipinapasa as hidden fields. Sine-check ng server kung nasa range lahat ng value at nire-reject kapag hindi — maliit ang request, consistent ang scoring, pero hindi pa rin trusted ang browser."

[Click Submit.]

"Nag-tagal ng konti, at may rason: hindi lang display ang nangyari. Sa isang transaction, sine-save yung assessment, academic record, at matches. Kapag may isang part na fail, walang naisave — kaya hindi pwedeng may recommendation na walang assessment sa likod."

---

## 6. Results — Top 3 Matches

[Show ang results page.]

"Hindi isang program lang ang binibigay — top 3, ranked, may score bawat isa."

[Point sa cards.]

"12 program labels, 24 numeric features: subject scores, interests, skills, at yung quiz scores. Yung model, trained sa mga 1,100 synthetic records."

"Honest po: structured starting point ito, hindi verdict. Consistent at explainable sa inputs, pero synthetic ang training data — yun yung pinakamalaking limitation namin."

[Click ang roadmap ng top match.]

---

## 7. Roadmap at Lesson Quiz

"Recommendation lang ang madaling parte. Ang mahirap, ano ang gagawin niya pagkatapos."

[Point sa lesson list.]

"Bawat program, may ordered lessons — 43 lessons total sa 12 programs, authored sa catalog, hindi generated."

[Point sa first lesson, tapos sa mga locked.]

"First lesson unlocked, lahat ng kasunod locked. Server ang nag-e-enforce niyan, hindi lang drawing sa screen — hindi ka makakalaktaw kahit baguhin mo yung address."

[Open ang first lesson.]

"Bawat lesson, 3 questions."

[Answer, then submit.]

"Kailangan perfect score para ma-unlock yung next lesson. Kapag may namiss, locked pa rin at pwede mag-retry — walang penalty."

[Show ang unlocked lesson at XP total.]

"Pag perfect: nag-unlock yung next at plus 50 XP. Once lang per lesson — hindi pwedeng i-farm."

[Balik sa dashboard.]

"Ito na yung dashboard, may progress at XP na — makikita agad yung ginawa niya limang minuto lang ang nakalipas."

---

## 8. Assessment History at Comparison

[Open ang assessment history.]

"Hindi nire-replace ang lumang assessment — naka-record lahat. Bawat row: kailan, anong strand, at anong recommendation."

[Open ang isang assessment.]

"Detail view: buong replay ng subjects, interests, skills, at matches noong time na yun. Hindi nire-recompute ngayon, kasi mababago ang history."

[Compare ang dalawang assessment.]

"Dito ako magtuturo sa teacher: side by side. Makikita kung saan umangat at bumaba, at kung gumalaw ba yung shortlist."

"Kapag hindi gumalaw, information din yun — mas malakas ang case na mag-commit sa program kung steady sa dalawang assessment."

---

## 9. System Evaluation Form

[Open ang evaluation page.]

"Feature din ng system ang evaluation, hindi papel."

"Dalawang instrument, base sa ISO 25010: 18-indicator at 27-indicator. Naka-group per quality characteristic — functional suitability, usability, reliability, security, at iba pa. May rating at comments."

"Kapag flat list ng 27 numbers, wala kang makukuha. Kapag grouped, may action sentence: mataas ang usability, mababa ang performance efficiency."

[Rate ang ilang indicators, then submit.]

"Saved with the evaluator details at kung anong instrument — kaya hindi pinagsasama-sama ang sagot mula sa magkaibang instrument na parang parehong tanong."

---

## 10. Admin — Evaluations at PDF Export

[Second browser window, login as admin.]

"Same login form — pero tingnan ang navigation."

[Point sa admin links.]

"Wala ito sa navigation ng student, at protected sa server by role. Hindi lang nakatago — nire-refuse talaga."

[Open ang evaluations list, then one response.]

"Nakikita kung sino ang nag-submit, anong instrument, kailan, at average. Sa detail, per-characteristic scores — traceable pabalik sa indicators."

[Export PDF, buksan ang file.]

"Ito yung export: ginagawang formatted document, tapos convert to PDF, para magamit outside the system. Note po: kailangan ng LibreOffice sa machine — yun lang yung feature na hindi gagana kung wala."

---

## 11. Admin — Security Monitoring

[Open ang security page.]

"Ito yung page na wala sa typical student project."

[Point sa counters.]

"Ito yung attack probes na nakita ng system: SQL injection, XSS, path traversal, at iba pa — 8 families. Ini-inspect ang request, kinaklasipika, binibilang."

"Batched ang counting — every few seconds ang write, para hindi maging performance problem yung monitoring."

"Para malinaw: record ito, hindi shield. Hindi ito nagba-block. Ang blocking, galing sa framework defences, parameterized queries, at rate limiter."

---

## 12. Access Check at Closing

[As student, i-paste ang admin page address sa address bar.]

"Isang check pa. Student pa rin ako, at pumunta ako direkta sa admin address."

"Nire-refuse. Role sa server ang nagde-decide. Hiding a link is not security — refusing the request is."

[Logout.]

"Sign out — clear ang cookie, balik sa landing page."

"Sa madaling salita: register at verify ng email, assessment, top 3 matches from a trained model, roadmap na may locked lessons at quiz, history at comparison, ISO 25010 evaluation na may PDF export, at admin tools para sa evaluations at security."

"Ang confident kami: kumpleto ang workflow end to end, server-enforced ang rules, at tunay na model ang recommendation. Ang honest kami: synthetic ang training data at walang automated tests — yun ang next iteration."

"Salamat po, sir. Open kami sa questions."
