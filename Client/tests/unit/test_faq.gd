extends TestCase


func test_every_question_has_an_answer_and_a_place() -> void:
	var locale: String = I18n.locale
	for language: String in I18n.LOCALES:
		I18n.set_language(language)
		for topic: String in FaqScreen.TOPICS:
			check(not I18n.t("ui.faq.q." + topic).begins_with("ui."), topic + " has no question in " + language)
			var answer: String = FaqScreen.answer(topic)
			check(not answer.begins_with("ui.") and not answer.contains("{"), "%s has no answer in %s" % [topic, language])
	I18n.set_language(locale)
